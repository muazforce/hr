# Rujukan API

- Alamat asas: `https://mf-socihr.onrender.com/api`
- Format: JSON (camelCase). Laporan dipulangkan sebagai fail PDF atau Excel.
- Pengesahan: header `Authorization: Bearer <token>` daripada `POST /auth/login`. Token sah 60 minit.
- Ralat: `{ "message": "..." }`. Ralat validasi menggunakan format standard ASP.NET Core.

## Akses

| Simbol | Maksud |
| --- | --- |
| Awam | Tiada token diperlukan |
| Semua | Mana-mana pengguna yang log masuk |
| SA | SuperAdmin sahaja |
| Jabatan | Semua, tetapi DeptAdmin terhad kepada jabatannya |

Semua sekatan dikuatkuasakan oleh API, bukan sekadar disembunyikan dalam frontend. Permintaan yang tidak dibenarkan menerima status 403. DeptAdmin yang tidak mempunyai jabatan tidak dapat melihat data staf.

`*` Sesi dikongsi oleh semua jabatan. DeptAdmin tidak boleh memadam sesi, atau membuang post daripadanya, jika jabatan lain sudah merekodkan tanda di situ.

## Auth

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| POST | `/auth/login` | Log masuk | Awam |
| POST | `/auth/2fa/verify` | Sahkan kod 2FA | Awam (perlu `pendingToken`) |
| POST | `/auth/2fa/setup` | Jana rahsia 2FA | Semua |
| POST | `/auth/2fa/enable` | Hidupkan 2FA | Semua |
| POST | `/auth/2fa/disable` | Matikan 2FA | Semua |
| GET | `/auth/schema` | Senarai jadual dan kolum | SA |

## Users

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/users` | Senarai pengguna | SA |
| POST | `/users` | Cipta pengguna | SA |
| PUT | `/users/{id}` | Tukar nama, kata laluan atau jabatan pengguna lain | SA |
| DELETE | `/users/{id}` | Padam pengguna lain | SA |

## Staff

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/staff` | Senarai staf (`search`, `department`, `status`, `includeArchived`) | Jabatan |
| GET | `/staff/paged` | Senarai staf berhalaman | Jabatan |
| GET | `/staff/{id}` | Maklumat staf | Jabatan |
| GET | `/staff/{id}/performance` | Prestasi staf (`from`, `to`) | Jabatan |
| GET | `/staff/engagement-stats` | Statistik engagement semua staf | Jabatan |
| POST | `/staff` | Tambah staf | Jabatan |
| PUT | `/staff/{id}` | Kemas kini staf | Jabatan |
| PATCH | `/staff/{id}/toggle-status` | Tukar Active / Inactive | Jabatan |
| DELETE | `/staff/{id}` | Padam staf secara kekal | SA |
| POST | `/staff/{id}/archive` | Arkib staf | SA |
| POST | `/staff/{id}/restore` | Pulihkan staf | SA |
| GET | `/staff/archived` | Senarai staf diarkib | SA |

## MonitoringSession

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/monitoringsession` | Senarai sesi (`includeArchived`) | Semua |
| GET | `/monitoringsession/{id}` | Maklumat sesi | Semua |
| GET | `/monitoringsession/archived` | Senarai sesi diarkib | SA |
| POST | `/monitoringsession` | Cipta sesi | Semua |
| PUT | `/monitoringsession/{id}` | Kemas kini sesi | Semua* |
| DELETE | `/monitoringsession/{id}` | Padam sesi secara kekal | Semua* |
| POST | `/monitoringsession/{id}/archive` | Arkib sesi | Semua |
| POST | `/monitoringsession/{id}/restore` | Pulihkan sesi | SA |
| PATCH | `/monitoringsession/posts/{postId}/link` | Kemas kini pautan post | Semua |
| POST | `/monitoringsession/{sessionId}/add-staff` | Tambah staf ke sesi | Jabatan |
| DELETE | `/monitoringsession/{sessionId}/staff/{staffId}` | Buang staf daripada sesi | Jabatan |
| GET | `/monitoringsession/{id}/report` | PDF satu sesi | Jabatan |
| GET | `/monitoringsession/{id}/report-excel` | Excel satu sesi | Jabatan |
| POST | `/monitoringsession/multi-report` | PDF beberapa sesi | Jabatan |
| POST | `/monitoringsession/multi-report-excel` | Excel beberapa sesi | Jabatan |
| POST | `/monitoringsession/custom-report` | PDF tersuai | Jabatan |

## Engagement

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/engagement?sessionId={id}` | Senarai engagement dalam sesi | Jabatan |
| PATCH | `/engagement/{id}/action` | Tanda `like`, `comment` atau `share` | Jabatan |
| PATCH | `/engagement/{id}/status` | Tukar status | Jabatan |
| PATCH | `/engagement/{id}/reason` | Simpan sebab (maksimum 500 aksara) | Jabatan |
| POST | `/engagement/bulk-update` | Tukar status secara pukal | Jabatan |

## Dashboard

Kebanyakan laluan menerima `from` dan `to`.

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/dashboard/kpi` | Ringkasan utama | Jabatan |
| GET | `/dashboard/staff-ranking` | Kedudukan staf (`limit`, `order`) | Jabatan |
| GET | `/dashboard/trend` | Trend | Jabatan |
| GET | `/dashboard/leaderboard` | Leaderboard (`department`) | Jabatan |
| GET | `/dashboard/monthly` | Data bulanan (`year`) | Jabatan |
| GET | `/dashboard/weekly` | Data mingguan | Jabatan |
| GET | `/dashboard/heatmap` | Heatmap (`year`) | Jabatan |
| GET | `/dashboard/platform-comparison` | Perbandingan platform | Jabatan |
| GET | `/dashboard/company-performance` | Prestasi syarikat | Jabatan |
| GET | `/dashboard/session-comparison` | Banding dua sesi (`sessionA`, `sessionB`) | Jabatan |
| POST | `/dashboard/snapshot/create` | Simpan snapshot | SA |
| GET | `/dashboard/snapshot/list` | Senarai snapshot | SA |
| GET | `/dashboard/snapshot/{id}` | Buka snapshot | SA |
| DELETE | `/dashboard/snapshot/{id}` | Padam snapshot | SA |

## Reports

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/reports/pdf` | Laporan keseluruhan PDF (`from`, `to`, `departments`, `show...`) | Jabatan |
| GET | `/reports/excel` | Laporan keseluruhan Excel | Jabatan |
| POST | `/reports/custom-excel` | Laporan Excel tersuai | Jabatan |

## Company, Department, Platform, Audit

| Kaedah | Laluan | Fungsi | Akses |
| --- | --- | --- | --- |
| GET | `/company` | Senarai syarikat | Semua |
| POST | `/company` | Tambah syarikat | SA |
| GET | `/company/{id}/performance` | Prestasi syarikat | SA |
| DELETE | `/company/{id}` | Padam syarikat yang tidak digunakan | SA |
| GET | `/department` | Senarai jabatan | Semua |
| POST | `/department` | Tambah jabatan | SA |
| DELETE | `/department/{id}` | Padam jabatan yang tiada staf | SA |
| GET | `/platform` | Senarai platform | Semua |
| GET | `/audit` | Sejarah perubahan status engagement | SA |
| GET | `/audit/security` | Log keselamatan | SA |

## Health

`GET /health` (tanpa `/api`) ialah laluan awam yang memulangkan `{"status":"healthy","timestamp":"..."}`. Ia tidak menyemak database.
