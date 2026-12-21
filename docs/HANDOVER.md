# Dokumen Serahan SociHR

| Perkara | Butiran |
| --- | --- |
| Sistem | SociHR, pemantauan engagement media sosial staf |
| Pembangun | @syaakiirr |
| URL | https://mf-socihr.onrender.com |
| Kod sumber | https://github.com/muazforce/hr (branch `main`) |
| Tarikh serahan | ____________________ |

**Jangan tulis kata laluan atau kunci dalam dokumen ini.** Serahkan melalui password manager syarikat atau secara bersemuka.

## 1. Akaun platform

| Platform | Kegunaan | Penerima boleh log masuk | Akses pembangun dibuang |
| --- | --- | --- | --- |
| Email pendaftaran | Pemulihan semua akaun | ☐ | ☐ |
| GitHub (`muazforce`) | Kod sumber | ☐ | ☐ |
| Supabase | Database | ☐ | ☐ |
| Render (`mf-socihr`) | Hosting | ☐ | ☐ |
| cron-job.org | Memastikan service tidak tidur | ☐ | ☐ |

☐ Peranti 2FA dan recovery code bagi setiap akaun telah dipindahkan kepada syarikat.

## 2. Credential

| Perkara | Diserahkan | Ditukar oleh syarikat |
| --- | --- | --- |
| Akaun SuperAdmin SociHR (sekurang-kurangnya dua) | ☐ | ☐ |
| Kata laluan database dan `ConnectionStrings__DefaultConnection` | ☐ | ☐ |
| `JWT__Key` | ☐ | ☐ |
| `ADMIN_PASSWORD` | ☐ | ☐ |

Cara menukarnya ada dalam [OPERATIONS.md](OPERATIONS.md).

## 3. Dokumen dan fail

| Fail | Kandungan | Diterima |
| --- | --- | --- |
| [README.md](../README.md) | Setup, env var, test | ☐ |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Seni bina dan aliran sistem | ☐ |
| [DATABASE.md](DATABASE.md) | Struktur database dan skrip SQL | ☐ |
| [API.md](API.md) | Senarai API dan akses | ☐ |
| [OPERATIONS.md](OPERATIONS.md) | Deploy, backup, penyelesaian masalah | ☐ |
| Manual pengguna (PDF dan video di menu **User Manual** dalam sistem; sumber di `user manual/`) | Panduan untuk HR | ☐ |
| `socihr-backup.dump` (diserahkan berasingan, tidak disimpan dalam repo) | Backup database | ☐ |

## 4. Isu yang diketahui

### Keselamatan

| # | Isu | Kesan | Cadangan |
| --- | --- | --- | --- |
| 1 | Had kadar dalam `appsettings.json` tidak berkuat kuasa kerana `EnableEndpointRateLimiting` ialah `false` | Tiada had 5 cubaan log masuk seminit. Penguncian akaun selepas 5 kali gagal ialah kawalan berasingan | Hidupkan tetapan itu, uji, dan semak pengesanan IP di belakang proksi Render |
| 2 | Kata laluan pengguna boleh sependek 4 aksara | Mudah diteka | Naikkan had minimum |
| 3 | Sejarah git mengandungi kata laluan database dan kunci JWT lama | Sesiapa yang boleh membaca repo boleh melihatnya | Pastikan kedua-duanya telah ditukar dan repo ialah Private |
| 4 | Sejarah git dan `video/SociHR-motion-24s.mp4` mengandungi nama staf sebenar | Data peribadi staf boleh dilihat oleh sesiapa yang boleh membaca repo | Kekalkan repo sebagai Private dan jangan kongsi video itu di luar syarikat |
| 5 | `npm audit` melaporkan 3 amaran pada dependency frontend: `react-router` dan `dompurify` (high), `react-router-dom` (moderate) | Belum dinilai satu per satu. Sebahagian amaran `react-router` melibatkan server rendering, yang tidak digunakan | Jalankan `npm audit fix` dalam `socihr-frontend`, kemudian uji semula sistem |

### Fungsi

| # | Isu | Kesan |
| --- | --- | --- |
| 6 | Pengguna tidak boleh menukar kata laluan sendiri | Perlu SuperAdmin lain |
| 7 | Tiada skrin untuk menghidupkan 2FA | Hanya boleh melalui API |
| 8 | API tidak boleh membina database daripada kosong | Database baharu mesti dipulihkan daripada backup |
| 9 | `dotnet run -- --seed` tidak memuatkan data contoh kerana `seed-dummy-data.sql` tiada | Hanya menjejaskan setup developer |
| 10 | Alamat IP dalam log keselamatan mungkin alamat proksi Render, bukan pengguna | Kurang berguna untuk siasatan |
| 11 | Jadual `SessionCompany` wujud dalam database tetapi kosong dan tidak digunakan oleh kod | Tiada kesan pada sistem |

### Kod dan lesen

| # | Isu | Kesan |
| --- | --- | --- |
| 12 | 3 daripada 66 test backend gagal (B2, B3 dan `Login_AllowsAnonymous`) | Tiada kesan pada sistem semasa. Dua test ditulis salah, satu lagi meminta `[AllowAnonymous]` pada `Login` |
| 13 | `ReportsController.ExportPdf` dan `MonitoringPage.tsx` sangat besar | Lebih sukar diselenggara |
| 14 | Senarai CORS dan `package.json` masih mengandungi alamat lama | Tiada kesan pada production |
| 15 | QuestPDF menggunakan lesen Community | Syarikat perlu mengesahkan kelayakannya di https://www.questpdf.com/license/ |

### Hosting

| # | Isu | Kesan |
| --- | --- | --- |
| 16 | Service bergantung pada cron-job.org supaya tidak tidur, dan Cloudflare pernah menyekat ping itu | Halaman pertama mungkin lambat. Plan Render berbayar menghapuskan kebergantungan ini |
| 17 | Restore backup telah diuji pada PostgreSQL 17 tempatan (21 Disember 2026), tetapi belum pada projek Supabase baharu | Buat satu latihan restore ke projek Supabase baharu selepas serahan |

## 5. Semakan bersama

- ☐ Penerima berjaya log masuk ke SociHR sebagai SuperAdmin
- ☐ Dashboard, Monitoring, laporan PDF dan Excel berfungsi
- ☐ Penerima berjaya log masuk ke setiap platform
- ☐ Test run cron-job.org berjaya
- ☐ Repo GitHub ialah Private
- ☐ Backup diterima dan disimpan dengan selamat
- ☐ Isu dalam bahagian 4 telah diterangkan

## 6. Pengesahan

Dengan menandatangani di bawah, kedua-dua pihak mengesahkan bahawa perkara yang bertanda di atas telah diserahkan dan diterima.

| | Pembangun | Penerima |
| --- | --- | --- |
| Nama | | |
| Jawatan | | |
| Tandatangan | | |
| Tarikh | | |
