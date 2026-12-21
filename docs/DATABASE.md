# Struktur Database

PostgreSQL di Supabase, 12 jadual dalam schema `public`. Sistem menggunakan 11 daripadanya. Jadual `SessionCompany` kosong dan tidak digunakan oleh kod.

Senarai jadual telah disemak dengan backup production bertarikh 21 Disember 2026. Butiran kolum berdasarkan `socihr-backend/Data/AppDbContext.cs` dan `Models/`.

Nama jadual dan kolum menggunakan huruf besar, jadi SQL mesti memakai tanda petikan, contohnya `SELECT * FROM "Staff"`.

## Hubungan

```mermaid
erDiagram
    Department ||--o{ Users : "DepartmentID"
    MonitoringSession ||--o{ SessionPost : "SessionID"
    Platform ||--o{ SessionPost : "PlatformID"
    Company |o--o{ SessionPost : "CompanyID"
    MonitoringSession ||--o{ Engagement : "SessionID"
    SessionPost ||--o{ Engagement : "PostID"
    Staff ||--o{ Engagement : "StaffID"
    Engagement ||..o{ AuditTrail : "EngagementID (tiada FK dalam model)"
```

## Jadual

Semua kunci utama ialah UUID.

| Jadual | Kegunaan | Kolum |
| --- | --- | --- |
| `Users` | Akaun log masuk | `UserID`, `Username`, `PasswordHash`, `Role`, `DepartmentID`, `TotpSecret`, `TwoFactorEnabled`, `FailedLoginAttempts`, `LockoutEnd` |
| `Department` | Jabatan (nama unik) | `DepartmentID`, `DepartmentName`, `CreatedAt` |
| `Staff` | Staf yang dipantau | `StaffID`, `Fullname`, `Department`, `Position`, `Status`, `StaffType`, `CreatedAt`, `IsArchived`, `ArchivedBy`, `ArchivedAt` |
| `Company` | Syarikat | `CompanyID`, `CompanyName`, `CreatedAt` |
| `Platform` | Platform media sosial | `PlatformID`, `PlatformName` |
| `MonitoringSession` | Sesi pemantauan | `SessionID`, `SessionDate`, `CreatedBy`, `CreatedAt`, `IsArchived`, `ArchivedBy`, `ArchivedAt` |
| `SessionPost` | Post bagi setiap sesi, platform dan syarikat | `PostID`, `SessionID`, `PlatformID`, `CompanyID`, `PostLink` |
| `Engagement` | Tanda setiap staf bagi setiap post | `EngagementID`, `SessionID`, `PostID`, `StaffID`, `Status`, `IsLiked`, `IsCommented`, `IsShared`, `Reason`, `UpdatedBy`, `UpdatedAt` |
| `AuditTrail` | Sejarah perubahan status engagement | `AuditID`, `EngagementID`, `PreviousStatus`, `NewStatus`, `UpdatedBy`, `UpdatedAt` |
| `SecurityAudit` | Log masuk, perubahan pengguna, padam dan arkib | `AuditID`, `UserID`, `Username`, `Action`, `Details`, `IpAddress`, `CreatedAt` |
| `DashboardSnapshot` | Salinan dashboard yang disimpan (JSON) | `SnapshotID`, `SnapshotName`, `SnapshotDate`, `SnapshotData`, `CreatedBy`, `CreatedAt`, `Notes` |

## Nilai yang digunakan

| Kolum | Nilai |
| --- | --- |
| `Users.Role` | `SuperAdmin`, `DeptAdmin` |
| `Staff.Status` | `Active`, `Inactive`, `Archived` |
| `Staff.StaffType` | `Permanent`, `Intern` |
| `Engagement.Status` | `Completed`, `Missed` |

## Perkara yang perlu diketahui

- **`Staff.Department` ialah teks**, bukan rujukan kepada jadual `Department`. Jika nama jabatan ditukar terus dalam database, tukar juga dalam `Staff`.
- `Engagement` unik bagi gabungan `SessionID`, `PostID` dan `StaffID`.
- Memadam sesi atau staf turut memadam engagement dan sejarah auditnya **secara kekal**. Gunakan arkib jika data masih diperlukan.

## Perubahan schema

Projek ini **tidak menggunakan EF Core Migrations**. Untuk menambah kolum:

1. Tambah property dalam `Models/` dan pemetaan dalam `AppDbContext.cs`.
2. Tambah `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` dalam `Startup/DatabaseSetup.cs`, atau jalankan SQL secara manual sebelum deploy.

Startup hanya mencipta jadual `Department` dan `SecurityAudit` serta beberapa kolum pada `Users` dan `Staff`. **Ia tidak boleh membina database daripada kosong.** Untuk database baharu, pulihkan backup (lihat [OPERATIONS.md](OPERATIONS.md)).

## Skrip SQL

Skrip dalam `socihr-backend/Data/Scripts/` ialah skrip lama yang dijalankan secara manual. Tiada satu pun dijalankan secara automatik.

| Skrip | Kesan |
| --- | --- |
| `DROP_ALL_TABLES.sql` | **BAHAYA:** memadam jadual dan semua datanya |
| `CLEAR_ALL_DATA.sql` | **BAHAYA:** memadam sesi, engagement, staf, platform dan semua pengguna kecuali `admin` |
| `UPDATE_PLATFORMS.sql` | **BAHAYA:** memadam platform Twitter dan LinkedIn serta data berkaitan |
| `FIX_PENDING_STATUS.sql` | Menukar status `Pending` kepada `Missed` |
| `ADD_COMPANY_TABLE.sql` | Mencipta jadual `Company` dan **memasukkan 4 syarikat contoh** |
| `ADD_*.sql` lain, `QUICK_FIX_ARCHIVE.sql` | Menambah kolum |
| `CREATE_DASHBOARD_SNAPSHOT_TABLE.sql` | Mencipta jadual `DashboardSnapshot` |

Jangan jalankan skrip bertanda BAHAYA pada database production.
