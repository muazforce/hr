# Seni Bina Sistem SociHR

## Gambaran keseluruhan

Satu service di Render menjalankan semuanya: API dan laman web dihidangkan oleh aplikasi ASP.NET Core yang sama.

```mermaid
flowchart LR
    U[Pelayar web pengguna] -->|HTTPS| R[Render: mf-socihr<br/>ASP.NET Core 8 + fail React]
    C[cron-job.org] -->|GET /health| R
    R -->|PostgreSQL, Session pooler| S[(Supabase)]
    G[GitHub: muazforce/hr<br/>branch main] -->|auto-deploy| R
```

| Komponen | Teknologi | Lokasi |
| --- | --- | --- |
| Frontend | React 19, TypeScript, Vite, TanStack Query, ECharts | `socihr-frontend/` |
| Backend | ASP.NET Core 8, Entity Framework Core | `socihr-backend/` |
| Database | PostgreSQL | Supabase |
| Laporan | QuestPDF (PDF), ClosedXML (Excel) | `socihr-backend/Reports/` dan `ReportsController` |
| Hosting | Docker | Render |

Dalam production, frontend memanggil API melalui `/api` pada alamat yang sama. Pertukaran URL Render tidak memerlukan perubahan kod.

`docker-compose.yml` dan `nginx/` ialah pilihan untuk menjalankan dua salinan API di belakang nginx. Ia tidak digunakan di Render.

## Aliran permintaan

Susunan middleware dalam `Program.cs`:

1. Pengendali ralat (balas 500 tanpa butiran dalaman)
2. CORS, pemampatan, had kadar
3. Fail statik (frontend)
4. Pengesahan JWT dan kebenaran peranan
5. Sekatan token 2FA yang belum selesai
6. Controller, `/health`, kemudian `index.html` untuk laluan lain

## Log masuk

```mermaid
sequenceDiagram
    participant B as Pelayar
    participant A as API
    participant D as Database
    B->>A: POST /api/auth/login
    A->>D: Cari pengguna, semak BCrypt
    alt 2FA dihidupkan
        A-->>B: pendingToken (sah 5 minit)
        B->>A: POST /api/auth/2fa/verify + kod
    end
    A-->>B: Token JWT (sah 60 minit)
    B->>A: Permintaan lain dengan Authorization: Bearer
```

- Token dan maklumat pengguna disimpan dalam `localStorage` pelayar.
- Akaun dikunci 15 minit selepas 5 kali kata laluan salah.
- 2FA hanya boleh dihidupkan melalui API. Tiada skrin untuknya dalam frontend.

## Aliran kerja utama

1. Admin mencipta sesi pemantauan dan memilih syarikat serta platform.
2. Sistem mencipta satu `SessionPost` bagi setiap gabungan syarikat dan platform.
3. Sistem mencipta satu `Engagement` bagi setiap staf aktif untuk setiap post, dengan status `Missed`.
4. Admin menanda Like, Comment dan Share. Status menjadi `Completed` hanya apabila ketiga-tiganya ditanda.
5. Dashboard, leaderboard dan laporan mengira daripada tanda tersebut.

**Kadar siap = jumlah tanda ÷ (bilangan engagement × 3) × 100.** Sesi yang diarkibkan tidak dikira.

Data dashboard disimpan dalam cache sehingga 30 saat, jadi perubahan baharu mungkin lewat dipaparkan.

## Startup

Setiap kali bermula, API menyemak sambungan database, menambah beberapa jadual dan kolum yang tiada (lihat [DATABASE.md](DATABASE.md)), dan mencipta pengguna `admin` jika belum wujud serta `ADMIN_PASSWORD` ditetapkan.

API tetap berjalan walaupun database gagal disambung. `/health` tidak menyemak database, jadi status `healthy` tidak bermaksud database berfungsi.
