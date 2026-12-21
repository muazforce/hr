using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using socihr_backend.Contracts;
using socihr_backend.Controllers;
using socihr_backend.Data;
using socihr_backend.Models;

namespace socihr_backend.Tests.Integration;

public class DepartmentAccessTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Department _hr = new() { DepartmentID = Guid.NewGuid(), DepartmentName = "HR" };
    private readonly MonitoringSession _session = new() { SessionID = Guid.NewGuid(), SessionDate = DateOnly.FromDateTime(DateTime.UtcNow) };
    private readonly SessionPost _post;
    private readonly Staff _hrStaff = new() { StaffID = Guid.NewGuid(), FullName = "Hana", Department = "HR" };
    private readonly Staff _itStaff = new() { StaffID = Guid.NewGuid(), FullName = "Imran", Department = "IT" };
    private readonly Engagement _hrEngagement;
    private readonly Engagement _itEngagement;

    public DepartmentAccessTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var platform = new Platform { PlatformID = Guid.NewGuid(), PlatformName = "Facebook" };
        var company = new Company { CompanyID = Guid.NewGuid(), CompanyName = "Alpha" };
        _post = new SessionPost { PostID = Guid.NewGuid(), SessionID = _session.SessionID, PlatformID = platform.PlatformID, CompanyID = company.CompanyID };
        _hrEngagement = NewEngagement(_hrStaff);
        _itEngagement = NewEngagement(_itStaff);

        _db.AddRange(_hr, platform, company, _session, _post, _hrStaff, _itStaff, _hrEngagement, _itEngagement);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _cache.Dispose();
        _db.Dispose();
    }

    private Engagement NewEngagement(Staff staff) => new()
    {
        EngagementID = Guid.NewGuid(),
        SessionID = _session.SessionID,
        PostID = _post.PostID,
        StaffID = staff.StaffID
    };

    private T As<T>(T controller, string role, Guid? departmentId = null) where T : ControllerBase
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "tester"),
            new(ClaimTypes.Role, role)
        };
        if (departmentId.HasValue) claims.Add(new Claim("DepartmentID", departmentId.Value.ToString()));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) }
        };
        return controller;
    }

    private T AsHr<T>(T controller) where T : ControllerBase => As(controller, "DeptAdmin", _hr.DepartmentID);
    private EngagementController Engagements => new(_db);
    private MonitoringSessionController Sessions => new(_db);
    private DashboardController Dashboard => new(_db, _cache);

    private static string Body(IActionResult result) =>
        JsonSerializer.Serialize(result.Should().BeOfType<OkObjectResult>().Subject.Value);

    private static void ShouldBeForbidden(IActionResult result)
    {
        if (result is ForbidResult) return;
        result.Should().BeAssignableTo<ObjectResult>().Which.StatusCode.Should().Be(403);
    }

    private void Tick(Engagement engagement)
    {
        engagement.IsLiked = true;
        _db.SaveChanges();
    }

    [Theory]
    [InlineData(typeof(CompanyController), "Create")]
    [InlineData(typeof(CompanyController), "Delete")]
    [InlineData(typeof(CompanyController), "GetPerformance")]
    [InlineData(typeof(DepartmentController), "Create")]
    [InlineData(typeof(DepartmentController), "Delete")]
    [InlineData(typeof(DashboardController), "CreateSnapshot")]
    [InlineData(typeof(DashboardController), "GetSnapshots")]
    [InlineData(typeof(DashboardController), "GetSnapshot")]
    [InlineData(typeof(DashboardController), "DeleteSnapshot")]
    [InlineData(typeof(MonitoringSessionController), "RestoreSession")]
    [InlineData(typeof(MonitoringSessionController), "GetArchivedSessions")]
    [InlineData(typeof(AuditController), "GetAll")]
    [InlineData(typeof(AuditController), "GetSecurity")]
    public void SuperAdminOnly(Type controller, string method)
    {
        controller.GetMethod(method)!.GetCustomAttributes<AuthorizeAttribute>()
            .Concat(controller.GetCustomAttributes<AuthorizeAttribute>())
            .Should().Contain(a => a.Roles == "SuperAdmin");
    }

    [Fact]
    public async Task EngagementList_IsLimitedToOwnDepartment()
    {
        var own = Body(await AsHr(Engagements).GetBySession(_session.SessionID));
        own.Should().Contain("Hana").And.NotContain("Imran");

        var all = Body(await As(Engagements, "SuperAdmin").GetBySession(_session.SessionID));
        all.Should().Contain("Hana").And.Contain("Imran");
    }

    [Fact]
    public async Task DeptAdmin_CanUpdateOwnDepartment()
    {
        var result = await AsHr(Engagements).UpdateAction(_hrEngagement.EngagementID, new UpdateActionRequest("like", true));
        result.Should().BeOfType<OkObjectResult>();
        _hrEngagement.IsLiked.Should().BeTrue();
    }

    [Fact]
    public async Task DeptAdmin_CannotUpdateOtherDepartment()
    {
        var id = _itEngagement.EngagementID;
        ShouldBeForbidden(await AsHr(Engagements).UpdateAction(id, new UpdateActionRequest("like", true)));
        ShouldBeForbidden(await AsHr(Engagements).UpdateStatus(id, new UpdateStatusRequest("Completed")));
        ShouldBeForbidden(await AsHr(Engagements).UpdateReason(id, new UpdateReasonRequest("x")));
        ShouldBeForbidden(await AsHr(Engagements).BulkUpdateStatus(new BulkUpdateRequest([_hrEngagement.EngagementID, id], "Completed")));

        (await _db.Engagements.AsNoTracking().ToListAsync()).Should().OnlyContain(e => e.Status == "Missed" && !e.IsLiked && e.Reason == null);
    }

    [Fact]
    public async Task DeptAdminWithoutDepartment_SeesNothing()
    {
        foreach (var departmentId in new Guid?[] { null, Guid.NewGuid() })
        {
            Body(await As(Engagements, "DeptAdmin", departmentId).GetBySession(_session.SessionID)).Should().Be("[]");
            Body(await As(new StaffController(_db), "DeptAdmin", departmentId).GetAll(null, null, null)).Should().Be("[]");
            ShouldBeForbidden(await As(new StaffController(_db), "DeptAdmin", departmentId).GetById(_hrStaff.StaffID));
            ShouldBeForbidden(await As(new StaffController(_db), "DeptAdmin", departmentId).Create(new StaffRequest("New", "IT", null)));
        }
    }

    [Fact]
    public async Task StaffList_IsLimitedToOwnDepartment()
    {
        Body(await AsHr(new StaffController(_db)).GetAll(null, "IT", null)).Should().Contain("Hana").And.NotContain("Imran");
        ShouldBeForbidden(await AsHr(new StaffController(_db)).GetById(_itStaff.StaffID));
        ShouldBeForbidden(await AsHr(new StaffController(_db)).Update(_itStaff.StaffID, new StaffRequest("X", "HR", null)));
    }

    [Fact]
    public async Task DashboardCharts_AreScopedAndNotSharedThroughCache()
    {
        async Task<string[]> Load(string role, Guid? dept) =>
        [
            Body(await As(Dashboard, role, dept).GetMonthly(null)),
            Body(await As(Dashboard, role, dept).GetWeekly(null, null)),
            Body(await As(Dashboard, role, dept).GetPlatformComparison(null, null)),
            Body(await As(Dashboard, role, dept).GetHeatmap(null)),
            Body(await As(Dashboard, role, dept).GetCompanyPerformance(null, null))
        ];

        (await Load("SuperAdmin", null)).Should().OnlyContain(b => b.Contains("\"Total\":6"));
        (await Load("DeptAdmin", _hr.DepartmentID)).Should().OnlyContain(b => b.Contains("\"Total\":3"));
    }

    [Fact]
    public async Task SessionComparison_HidesOtherDepartments()
    {
        var id = _session.SessionID;
        Body(await AsHr(Dashboard).CompareSessions(id, id)).Should().Contain("\"HR\"").And.NotContain("\"IT\"");
    }

    [Fact]
    public async Task DeptAdmin_CannotDeleteSessionWithOtherDepartmentsTicks()
    {
        Tick(_itEngagement);
        ShouldBeForbidden(await AsHr(Sessions).Delete(_session.SessionID));
        ShouldBeForbidden(await AsHr(Sessions).Update(_session.SessionID, new UpdateSessionRequest(_session.SessionDate, [], [])));
        (await _db.Engagements.CountAsync()).Should().Be(2);

        (await As(Sessions, "SuperAdmin").Delete(_session.SessionID)).Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeptAdmin_CanDeleteSessionWithOnlyOwnTicks()
    {
        Tick(_hrEngagement);
        (await AsHr(Sessions).Delete(_session.SessionID)).Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeptAdmin_CannotAddOrRemoveOtherDepartmentsStaff()
    {
        ShouldBeForbidden(await AsHr(Sessions).RemoveStaffFromSession(_session.SessionID, _itStaff.StaffID));

        _db.Engagements.Remove(_itEngagement);
        await _db.SaveChangesAsync();
        (await AsHr(Sessions).AddStaffToSession(_session.SessionID, new AddStaffToSessionRequest([_itStaff.StaffID])))
            .Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task SessionExcelReports_AreLimitedToOwnDepartment()
    {
        string Text(IActionResult result)
        {
            var file = result.Should().BeOfType<FileContentResult>().Subject;
            using var workbook = new ClosedXML.Excel.XLWorkbook(new MemoryStream(file.FileContents));
            return string.Join("|", workbook.Worksheets.SelectMany(w => w.CellsUsed()).Select(c => c.GetString()));
        }

        Text(await AsHr(Sessions).GenerateReportExcel(_session.SessionID)).Should().Contain("Hana").And.NotContain("Imran");
        Text(await AsHr(Sessions).GenerateMultiReportExcel(new MultiSessionReportRequest([_session.SessionID]))).Should().Contain("Hana").And.NotContain("Imran");
        Text(await As(Sessions, "SuperAdmin").GenerateReportExcel(_session.SessionID)).Should().Contain("Hana").And.Contain("Imran");
    }
}
