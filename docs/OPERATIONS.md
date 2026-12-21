# Panduan Operasi

Label menu Render dan Supabase mungkin berubah. Jangan simpan kata laluan atau kunci sebenar dalam dokumen ini.

## Rujukan cepat

| Perkara | Lokasi |
| --- | --- |
| Sistem | https://mf-socihr.onrender.com |
| Semakan kesihatan | https://mf-socihr.onrender.com/health |
| Log dan env var | Render → service → **Logs** / **Environment** |
| Database | Supabase → projek SociHR |
| Ping berkala | cron-job.org |

Senarai env var ada dalam [README](../README.md#environment-variables-production).

## Deploy

1. Jalankan `dotnet test` dalam `socihr-backend.Tests` dan `npm run build` dalam `socihr-frontend`.
2. Push ke branch `main`. Render membina `Dockerfile` dan deploy secara automatik jika Auto-Deploy dihidupkan.
3. Tunggu status **Live**, kemudian cari `Database connection: OK` dalam log.
4. Uji log masuk, Dashboard, Monitoring dan satu laporan PDF.

Jika versi baharu bermasalah, buka **Events** atau **Deploys** di Render dan pilih **Rollback** pada deploy terakhir yang baik. Rollback memulihkan kod sahaja, bukan data. Selepas itu, betulkan kod di `main`.

## Sistem bermasalah

| Gejala | Kemungkinan punca | Tindakan |
| --- | --- | --- |
| Halaman pertama sangat lambat | Service sedang bangun daripada tidur | Tunggu kira-kira seminit, kemudian semak cron-job.org |
| `An error occurred on the server.` semasa log masuk | Database tidak dapat dihubungi | Cari `Database connection FAILED` atau `Login error` dalam log. Semak sama ada projek Supabase dijeda atau kata laluan database berubah |
| `Incorrect username or password.` | Maklumat log masuk salah | Minta SuperAdmin lain menetapkan semula kata laluan |
| `Account temporarily locked...` | 5 kali kata laluan salah | Tunggu 15 minit |
| Service gagal bermula, log menyebut `JWT signing key is not configured` | `JWT__Key` tiada | Tetapkan `JWT__Key` di Render |
| Semua pengguna tiba-tiba terkeluar | `JWT__Key` ditukar | Log masuk semula |
| cron-job.org gagal dengan halaman "Just a moment..." | Cloudflare menyekat ping | Jika berterusan, naik taraf ke plan Render berbayar |
| cron-job.org gagal kerana jawapan terlalu besar | URL menghala ke halaman utama | Gunakan URL yang berakhir dengan `/health` |

`/health` tidak menyemak database. Untuk memastikan sistem benar-benar berfungsi, cuba log masuk.

## Tukar kata laluan database

Sistem tidak dapat mengakses database antara langkah 1 dan 3, jadi lakukan di luar waktu kerja.

1. Supabase → **Project Settings → Database → Reset database password**. Gunakan huruf dan nombor sahaja.
2. Render → **Environment** → kemas kini `ConnectionStrings__DefaultConnection`:

   ```
   Host=<HOST-SESSION-POOLER>;Port=5432;Database=postgres;Username=<USER>;Password=<KATA-LALUAN>;SSL Mode=Require;Trust Server Certificate=true
   ```

   Salin host dan user daripada **Connect → Session pooler** di Supabase.
3. Simpan dan deploy, kemudian uji log masuk.

## Tukar kunci JWT

1. Jana kunci baharu dalam PowerShell:

   ```powershell
   $b = New-Object byte[] 64; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
   ```

2. Kemas kini `JWT__Key` di Render, kemudian deploy. Semua pengguna perlu log masuk semula.

## Urus pengguna

- SuperAdmin mengurus akaun melalui **User Management**.
- Pengguna tidak boleh menukar kata laluan sendiri. SuperAdmin **lain** perlu melakukannya, jadi **sentiasa kekalkan sekurang-kurangnya dua akaun SuperAdmin**.
- `ADMIN_PASSWORD` hanya digunakan untuk mencipta `admin` jika akaun itu belum wujud. Menukarnya tidak mengubah kata laluan sedia ada.
- Jika akaun `admin` dipadam sementara `ADMIN_PASSWORD` masih ditetapkan, akaun itu akan dicipta semula pada startup berikutnya.

Jika pengguna kehilangan peranti 2FA, jalankan dalam Supabase **SQL Editor** selepas mengesahkan identitinya:

```sql
UPDATE "Users" SET "TwoFactorEnabled" = FALSE, "TotpSecret" = NULL WHERE "Username" = 'nama-pengguna';
```

## Backup

Buat sekurang-kurangnya seminggu sekali dan sebelum setiap perubahan database. Semak juga sama ada plan Supabase semasa menyediakan backup automatik.

`pg_dump` mesti sama versi atau lebih baharu daripada PostgreSQL di Supabase. Arahan ini akan meminta kata laluan:

```powershell
pg_dump -h <HOST-SESSION-POOLER> -p 5432 -U <USER> -d postgres -n public -F c -f socihr-backup.dump
```

Jika PowerShell memaparkan `pg_dump is not recognized`, gunakan laluan penuh, contohnya `& "C:\Program Files\PostgreSQL\17\bin\pg_dump.exe"`. Cara yang sama digunakan untuk `pg_restore`.

Selepas backup, semak bahawa ia datang daripada projek yang betul. Senarai ini mesti mengandungi `Staff`, `Engagement` dan `MonitoringSession`:

```powershell
pg_restore -l socihr-backup.dump | Select-String "TABLE DATA"
```

Fail backup mengandungi data staf dan hash kata laluan. Simpan di lokasi yang disulitkan dan terhad.

## Restore

Sentiasa pulihkan ke **projek Supabase baharu** dahulu, bukan terus ke production.

```powershell
pg_restore -h <HOST-PROJEK-BAHARU> -p 5432 -U <USER> -d postgres -n public --no-owner --no-privileges socihr-backup.dump
```

1. Semak bilangan rekod dalam `Staff`, `MonitoringSession` dan `Engagement`.
2. Tukar `ConnectionStrings__DefaultConnection` di Render kepada projek baharu.
3. Uji log masuk dan laporan.

> Diuji pada 21 Disember 2026 dengan PostgreSQL 17 tempatan: semua 12 jadual dipulihkan tanpa ralat, dan log masuk, dashboard serta laporan PDF dan Excel berfungsi. Restore ke projek Supabase baharu belum diuji, jadi buat satu latihan selepas serahan.

## Tukar URL sistem

Subdomain `onrender.com` tidak boleh ditukar selepas service dicipta. Untuk alamat tetap, tambah custom domain di Render → **Settings → Custom Domains**. Kemudian kemas kini cron-job.org, manual pengguna dan dokumen ini.

## Penyelenggaraan berkala

| Kekerapan | Tugas |
| --- | --- |
| Mingguan | Backup database, semak sejarah cron-job.org |
| Bulanan | Semak log ralat di Render dan log keselamatan dalam Audit Trail |
| Suku tahunan | Buang akaun pengguna yang tidak aktif, semak akses GitHub, Render dan Supabase, buat latihan restore |
| Suku tahunan | Kemas kini dependency (`npm audit`, `dotnet list package --vulnerable`) |
