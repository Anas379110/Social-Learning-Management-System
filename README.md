# Social Learning Management System (LMS)

[English](#english) | [العربية](#العربية)

## English

A social learning platform foundation: course catalog, cookie-based accounts, and exactly-once enrollment with a bilingual (Arabic/English) single-page UI.

### Features

- Public course catalog with lessons (`GET /api/courses`)
- Accounts via ASP.NET Core Identity cookie auth (`/register`, `/login`)
- Exactly-once enrollment per student per course, verified by a concurrent test that races two enrollments and proves a single row (`POST /api/courses/{id}/enroll`)
- Owner-only course list (`GET /api/my/courses`); anonymous calls get 401
- Bilingual UI (Arabic RTL / English LTR) served from the same app
- Docker image whose build stage runs the full test suite; CI builds it on every push

### Stack and honest substitutions

The project card names Angular, ASP.NET Core, SQL Server, SignalR and Azure. Current state: ASP.NET Core 8 backend with EF Core. SQL Server is substituted by PostgreSQL in deployment and SQLite in tests (zero-cost hosting); the single-page vanilla UI stands in for Angular for now; SignalR real-time discussions, video streaming and certificates are planned, not built yet.

### Tests

12 tests run in CI inside the Docker build: domain, enrollment race, HTTP auth flow, seeding, and page-serving checks.

### Run locally

```bash
dotnet test
ASPNETCORE_URLS=http://127.0.0.1:8000 dotnet run --project backend/SocialLms.Api
```

### Status

Active development on `build/lms-foundation`. Deployment is pending.

## العربية

أساس منصة تعلم اجتماعي: كتالوج مقررات، حسابات بكوكيز، وتسجيل في المقرر مرة واحدة بالضبط، مع واجهة ثنائية اللغة (عربي/إنجليزي).

### المزايا

- كتالوج مقررات عام مع الدروس (`GET /api/courses`)
- حسابات عبر ASP.NET Core Identity بكوكيز (`/register` و`/login`)
- تسجيل في المقرر مرة واحدة بالضبط لكل طالب، مُتحقق باختبار تزامن يسابق تسجيلين ويثبت صفاً واحداً (`POST /api/courses/{id}/enroll`)
- قائمة مقررات المالك فقط (`GET /api/my/courses`) والمجهول يتلقى 401
- واجهة ثنائية اللغة (عربي RTL / إنجليزي LTR) من نفس التطبيق
- صورة Docker تُشغّل مجموعة الاختبارات في مرحلة البناء، وCI يبنيها عند كل دفع

### الحزمة والاستبدالات الصادقة

البطاقة تذكر Angular وASP.NET Core وSQL Server وSignalR وAzure. الحالة الراهنة: خادم ASP.NET Core 8 مع EF Core. استُبدل SQL Server بـ PostgreSQL للنشر وSQLite للاختبارات (استضافة صفر كلفة)؛ والواجهة أحادية الصفحة بـ vanilla JS مكان Angular حالياً؛ ونقاشات SignalR الفورية والفيديو والشهادات مخططة ولم تُبنَ بعد.

### الاختبارات

12 اختباراً يعمل في CI داخل بناء Docker: المجال، سباق التسجيل، تدفق المصادقة HTTP، البذر، وتقديم الصفحة.

### الحالة

تطوير نشط على فرع `build/lms-foundation`. النشر لم يتم بعد.
