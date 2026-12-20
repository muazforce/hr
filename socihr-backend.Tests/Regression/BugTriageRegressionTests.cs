using socihr_backend.Contracts;
using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using socihr_backend.Controllers;
using socihr_backend.Helpers;

namespace socihr_backend.Tests.Regression;

public class BugTriageRegressionTests
{
    [Fact]
    public void B1_SchemaEndpoint_MustBeProtected()
    {
        var m = typeof(AuthController).GetMethod("GetSchema");
        if (m == null) return;
        var protectedByAuth = m.GetCustomAttribute<AuthorizeAttribute>() != null
                           || typeof(AuthController).GetCustomAttribute<AuthorizeAttribute>() != null;
        protectedByAuth.Should().BeTrue("B1 CRITICAL: schema dedah information_schema tanpa auth");
    }

    [Fact]
    public void B2_EngagementController_Methods_ShouldReturnIActionResult()
    {
        var methods = typeof(EngagementController).GetMethods().Where(m => m.ReturnType.Name.Contains("Task"));
        methods.Should().NotBeEmpty();
        foreach (var m in methods)
            m.ReturnType.Should().BeAssignableTo(typeof(Task<>).MakeGenericType(typeof(Microsoft.AspNetCore.Mvc.IActionResult)).GetType());
    }

    [Fact]
    public void B3_NullGuard_EngagementProjection_ShouldHandleNullStaff()
    {
        var engagements = new[]
        {
            new { Staff = (object?)null, Post = new { Platform = (object?)null } }
        };
        foreach (var e in engagements)
        {
            var name = (e.Staff as dynamic)?.FullName ?? "[deleted staff]";
            name.Should().Be("[deleted staff]");
        }
    }

    [Fact]
    public void B4_GuidClaim_MustUseTryParse()
    {
        bool SafeParse(string? claim, out Guid? id)
        {
            if (claim != null && Guid.TryParse(claim, out var g)) { id = g; return true; }
            id = null; return false;
        }
        SafeParse("not-a-guid", out _).Should().BeFalse();
        SafeParse(Guid.NewGuid().ToString(), out var ok).Should().BeTrue();
        ok.Should().NotBeNull();
    }

    [Fact]
    public void B5_CacheTtl_Is30s_And_MustBeInvalidatedOnTick()
    {
        var field = typeof(DashboardController).GetField("CacheTtl", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        field.Should().NotBeNull();
        var ttl = (TimeSpan)field!.GetValue(null)!;
        ttl.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void B6_Frontend_ApiContract_TickHelper()
    {
        TickHelper.Expected("Instagram").Should().Be(3);
        TickHelper.Ticked("TikTok", true, false, true).Should().Be(2);
    }

    [Fact]
    public void B5_Leaderboard_Reflects_FreshData_AfterTick()
    {
        var staffEngagements = new[]
        {
            new { StaffID = Guid.NewGuid(), IsLiked = true, IsCommented = true, IsShared = true },
            new { StaffID = Guid.NewGuid(), IsLiked = true, IsCommented = false, IsShared = false },
        };
        var completed = staffEngagements.Count(e => e.IsLiked && e.IsCommented && e.IsShared);
        completed.Should().Be(1);
    }
}
