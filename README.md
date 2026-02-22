# Billing Charge API

ASP.NET Core 8 asosida qurilgan, zamonaviy talablariga mos billing tizimi.
Account dan mablag' yechish (charge) va qaytarish (refund) amallarini bajaradi.

---

## Mundarija

1. [Texnik stek](#texnik-stek)
2. [Loyiha strukturasi](#loyiha-strukturasi)
3. [Arxitektura va pattern lar](#arxitektura-va-pattern-lar)
4. [Idempotency qanday amalga oshirilgan](#idempotency-qanday-amalga-oshirilgan)
5. [Database transaction lar](#database-transaction-lar)
6. [Isolation level — nima uchun ishlatiladi](#isolation-level--nima-uchun-ishlatiladi)
7. [Ledger pattern](#ledger-pattern)
8. [Concurrency — bir vaqtda kelgan so'rovlar](#concurrency--bir-vaqtda-kelgan-sorovlar)
9. [Ishga tushirish](#ishga-tushirish)
10. [Endpoint lar](#endpoint-lar)
11. [HTTP file orqali sinash](#http-file-orqali-sinash)

---

## Texnik stek

| Texnologiya | Versiya | Sabab |
|---|---|---|
| ASP.NET Core | 8.0 | Zamonaviy, yuqori unumdorli web framework |
| PostgreSQL | 16 | Quyida batafsil |
| Entity Framework Core | 8.0.11 | ORM — quyida batafsil |
| Npgsql EF Core Provider | 8.0.11 | EF Core uchun PostgreSQL driver |
| Docker | — | Mahalliy ishlab chiqishda PostgreSQL ni izolyatsiyalash |

### Nima uchun PostgreSQL?

Billing tizimlari uchun database tanlashda uchta asosiy variant ko'rib chiqildi:

| Database | Litsenziya | Bepul versiya | Xulosa |
|---|---|---|---|
| **PostgreSQL** | Open-source (MIT) | To'liq bepul, hech qanday cheklovsiz | **Tanlandi** |
| Microsoft SQL Server | Tijorat | Developer/Express — cheklangan (10 GB, ba'zi xususiyatlar yo'q) | Cheklangan |
| Oracle | Tijorat | Express Edition — kuchli cheklangan | Cheklangan |

PostgreSQL ning qo'shimcha afzalliklari:
- **`xmin` tizim ustuni** — har bir qatorda mavjud bo'lib, optimistic locking uchun alohida `RowVersion` ustun qo'shmasdan foydalanish mumkin
- **SERIALIZABLE Snapshot Isolation (SSI)** — 2PL (ikki fazali qulflash) o'rniga zamonaviy MVCC asosida ishlaydi
- **`FOR UPDATE`** — satr darajasida write lock qo'llash imkonini beradi
- Keng hamjamiyat qo'llab-quvvatlashi va bepul bulut xizmatlari (Supabase, Neon va boshqalar)

### Nima uchun Entity Framework Core?

EF Core quyidagi imkoniyatlar tufayli tanlandi:

- **Code-First migration** — database sxemasi C# kod orqali boshqariladi
- **`xmin` concurrency token** — `IsRowVersion()` orqali PostgreSQL tizim ustuniga ulash
- **Execution strategy** — `EnableRetryOnFailure()` bilan deadlock va serializatsiya xatolarini avtomatik qayta urinish
- **Change Tracker** — entity o'zgarishlarini avtomatik kuzatib, `UPDATE` so'rovlarini hosil qiladi
- **`FromSqlInterpolated`** — `SELECT ... FOR UPDATE` kabi PostgreSQL ga xos so'rovlarni xavfsiz parametrlash

### Nima uchun Unit of Work pattern?

**Unit of Work** bir nechta repository operatsiyalarini bitta database transaction ichida birlashtiradi.

Muammo: `ChargeService` ichida `AccountRepository` va `LedgerEntryRepository` ikki xil object. Agar ularni alohida saqlasak:
```
AccountRepository.Update(account)   → birinchi SaveChanges → OK
LedgerEntryRepository.Add(entry)    → ikkinchi SaveChanges → XATO bolsa?
```
Account yangilangan, lekin ledger entry yaratilmagan — **ma'lumot buziladi**.

Unit of Work yechimi:
```
UnitOfWork.ExecuteInTransactionAsync(() => {
    AccountRepository.Update(account)
    LedgerEntryRepository.Add(entry)
    SaveChanges()   ← ikkisi ham bitta transaction ichida
})
```
Agar istalgan joyda xato chiqsa, butun amal rollback qilinadi. Bu atomicity ni ta'minlaydi.

---

## Loyiha strukturasi

```
billing_mini_task.sln
├── src/
│   ├── Billing.Domain/              ← Biznes qoidalari (tashqi bog'liqliklar yo'q)
│   │   ├── Entities/
│   │   │   ├── Account.cs           ← Asosiy entity: balans, Debit(), Credit()
│   │   │   └── LedgerEntry.cs       ← Moliyaviy jurnal yozuvi; ForCharge() / ForRefund()
│   │   ├── Enums/
│   │   │   └── LedgerEntryType.cs   ← Charge = 1, Refund = 2
│   │   ├── Exceptions/              ← Domain xatoliklari (biznes qoidasi buzilganda)
│   │   └── Interfaces/              ← Repository va UoW interfeyslari
│   │
│   ├── Billing.Application/         ← Use case lar (Domain ga bog'liq, Infrastructure ga emas)
│   │   ├── UseCases/
│   │   │   ├── Charge/              ← ChargeCommand, ChargeResult, IChargeService, ChargeService
│   │   │   └── Refund/              ← RefundCommand, RefundResult, IRefundService, RefundService
│   │   └── DependencyInjection.cs
│   │
│   ├── Billing.Infrastructure/      ← EF Core, PostgreSQL, Repository implementatsiyalari
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── UnitOfWork.cs        ← Execution strategy + transaction boshqaruvi
│   │   │   ├── SeedData.cs          ← Ishlab chiqishda sinov ma'lumotlari
│   │   │   ├── Configurations/      ← EF Core Fluent API sozlamalari
│   │   │   ├── Repositories/        ← IAccountRepository, ILedgerEntryRepository
│   │   │   └── Migrations/          ← EF Core migration fayllari
│   │   └── DependencyInjection.cs
│   │
│   └── Billing.API/                 ← API qatlami (Controller, Middleware, Model)
│       ├── Controllers/
│       │   ├── ChargeController.cs  ← POST /api/charge
│       │   └── RefundController.cs  ← POST /api/refund
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs  ← Domain xatoliklarini HTTP javobga aylantiradi
│       ├── Models/
│       │   ├── Charge/              ← ChargeRequest, ChargeResponse, ErrorResponse ...
│       │   └── Refund/              ← RefundRequest, RefundResponse
│       ├── appsettings.json
│       └── Program.cs
│
└── docker-compose.yml               ← PostgreSQL container sozlamasi
```

---

## Arxitektura va pattern lar

### Clean Architecture

Loyiha to'rtta qatlamdan iborat. Bog'liqlik faqat ichkariga qarab yo'naladi:

```
API  →  Application  →  Domain
         ↑
   Infrastructure
```

- **Domain** — hech qanday tashqi kutubxonaga bog'liq emas
- **Application** — faqat Domain interfeyslarini biladi, Infrastructure ni bilmaydi
- **Infrastructure** — Domain interfeyslarini EF Core orqali amalga oshiradi
- **API** — faqat HTTP qatlami: so'rovni qabul qilib, use case ga uzatadi

### Repository pattern

Har bir entity uchun alohida repository — database so'rovlari Application qatlamidan ajratilgan.

### Factory method (LedgerEntry)

`new LedgerEntry(...)` o'rniga `LedgerEntry.ForCharge(...)` va `LedgerEntry.ForRefund(...)` — har bir tur uchun to'g'ri ma'lumotlar to'plami kafolatlanadi.

---

## Idempotency qanday amalga oshirilgan

**Muammo:** Mijoz bir xil so'rovni ikki marta yuborsa (tarmoq xatosi tufayli), account dan ikki marta pul yechilib qolmasligi kerak.

**Yechim: `externalTransactionId` asosida ikki qatlamli tekshiruv**

```
1-qadam (transaction tashqarisida — tezkor yo'l):
   LedgerEntry da externalTransactionId bor mi?
   → Ha: avvalgi natijani qaytaradi (idempotent: true), transaction ochilmaydi

2-qadam (transaction ichida — race condition himoyasi):
   Yana bir marta tekshiradi — ikkita parallel bir xil so'rov
   birinchi tekshiruvdan o'tib ketgan bo'lishi mumkin
   → Ha: avvalgi natijani qaytaradi

3-qadam (oxirgi himoya — database darajasi):
   LedgerEntries.ExternalTransactionId ustunida UNIQUE constraint mavjud
   Agar ikkita parallel so'rov application tekshiruvidan ham o'tib ketsa,
   database INSERT da faqat bittasi muvaffaqiyatli bo'ladi
```

`BalanceAfter` ustuni idempotent takrorlanishlar uchun saqlanadi — har safar bir xil `newBalance` qaytariladi.

---

## Database transaction lar

Har bir charge yoki refund amalida quyidagi operatsiyalar **bitta atomic transaction** ichida bajariladi:

```
BEGIN TRANSACTION
  1. Account ni SELECT FOR UPDATE bilan qulflash
  2. Balansni tekshirish
  3. LedgerEntry yaratish (INSERT)
  4. Account balansini yangilash (UPDATE)
COMMIT
```

Agar istalgan bosqichda xato chiqsa → `ROLLBACK` — hech narsa o'zgarmaydi.

`UnitOfWork.ExecuteInTransactionAsync` bu jarayonni EF Core execution strategy bilan o'raydi:

```csharp
var strategy = context.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    context.ChangeTracker.Clear();   // oldingi muvaffaqiyatsiz urinish holatini tozalash
    await using var tx = await context.Database.BeginTransactionAsync(isolationLevel);
    await operation();
    await context.SaveChangesAsync();
    await tx.CommitAsync();
});
```

---

## Isolation level — nima uchun ishlatiladi

### Charge — `RepeatableRead`

**Muammo:** Ikkita parallel charge so'rovi bir vaqtda account balansini tekshirsa, ikkalasi ham yetarli mablag' bor deb hisoblab, balans manfiyga tushishi mumkin.

**`RepeatableRead` + `SELECT FOR UPDATE` yechimi:**
- Transaction `SELECT FOR UPDATE` bilan account satrini qulflaydi
- Ikkinchi parallel transaction bir xil satrni qullashga uringanda kutadi
- Birinchisi commit qilgach, ikkinchisi qulfni oladi va yangilangan balansni ko'radi

```
Parallel so'rov 1: SELECT ... FOR UPDATE → qulf oldi, balans: 500
Parallel so'rov 2: SELECT ... FOR UPDATE → KUTADI...
So'rov 1: balansni 350 ga yangilab, COMMIT qildi
So'rov 2: endi qulfni oldi, balans: 350 (yangilangan)
```

### Refund — `Serializable`

**Muammo:** Refund da ikkita operatsiya mavjud: (1) mavjud refund larni o'qish, (2) yangi refund qo'shish. `RepeatableRead` da ikkita parallel refund ikkalasi ham eski snapshot ni o'qib, limitdan oshib ketishi mumkin.

**`Serializable` (SSI — Serializable Snapshot Isolation) yechimi:**
PostgreSQL ning SSI mexanizmi ikkita parallel refund o'rtasidagi R-W (Read-Write) konfliktni aniqlaydi. Biri `40001` (serialization_failure) xatosi bilan qayta urinishga majburlanadi. EF Core execution strategy bu xatoni ushlab, avtomatik qayta urinadi.

---

## Ledger pattern

Moliyaviy tizimlarda account balansini to'g'ridan-to'g'ri yangilash yetarli emas — **har bir moliyaviy harakat jurnal yozuvi sifatida saqlanishi shart.**

### LedgerEntry tuzilishi

| Ustun | Turi | Tavsif |
|---|---|---|
| `Id` | `int` | Avtomatik identifikator |
| `AccountId` | `varchar(50)` | Qaysi account ga tegishli |
| `Type` | `int` | `1` = Charge, `2` = Refund |
| `Amount` | `decimal(18,2)` | Charge da manfiy (−150.75), Refund da musbat (+50.00) |
| `Currency` | `varchar(10)` | Valyuta kodi |
| `ExternalTransactionId` | `varchar(100)` | Idempotency kaliti (UNIQUE) |
| `OriginalTransactionId` | `varchar(100)` | Faqat Refund uchun — asl charge ID si |
| `BalanceAfter` | `decimal(18,2)` | Amal bajarilgandan keyingi balans snapshot'i |
| `CreatedAt` | `timestamp` | Yaratilgan vaqt (UTC) |

### Nima uchun faqat balansni yangilash yetarli emas?

- **Audit izlanishi:** Har bir pul harakati qayd etiladi — kim, qachon, qancha?
- **Xatoliklarni tuzatish:** Jurnal yozuvlari bo'lmasa, balans noto'g'ri bo'lsa sababi aniqlanmaydi
- **Refund hisob-kitobi:** Qancha qaytarilganligi `LedgerEntry` lar orqali hisoblanadi
- **Moliyaviy muvofiqlik:** Bank va to'lov tizimlari jurnal talab qiladi

---

## Concurrency — bir vaqtda kelgan so'rovlar

Bir vaqtda bir nechta so'rov kelganda pul ikki marta yechilmasligi yoki haddan oshiq qaytarilmasligi uchun quyidagi mexanizmlar qo'llaniladi:

### 1. Pessimistic locking — `SELECT FOR UPDATE`

Account satrini yozish uchun qulflaydi. Parallel so'rov qulfni olishga uringanda, avvalgi transaction tugaguncha kutadi.

```sql
SELECT "Id", "Balance", xmin
FROM "Accounts"
WHERE "Id" = $1
FOR UPDATE
```

### 2. Optimistic locking — `xmin` (PostgreSQL tizim ustuni)

Har bir PostgreSQL satrida `xmin` mavjud — uni yangilagan transaction ID si. EF Core `UPDATE` so'roviga `WHERE xmin = @old_xmin` qo'shadi. Agar boshqa transaction satrni o'zgartirib bo'lgan bo'lsa, `DbUpdateConcurrencyException` otiladi. Alohida `RowVersion` ustun kerak emas.

```sql
UPDATE "Accounts"
SET "Balance" = $1
WHERE "Id" = $2 AND xmin = $3;  ← agar 0 satr yangilansa → concurrency xatosi
```

### 3. UNIQUE constraint — `ExternalTransactionId`

Database darajasidagi oxirgi himoya. Agar ikkita parallel so'rov application tekshiruvidan o'tib ketsa ham, faqat bitta `INSERT` muvaffaqiyatli bo'ladi.

### 4. Deadlock va serialization failure ni qayta urinish

EF Core execution strategy `EnableRetryOnFailure` orqali:

| PostgreSQL xato kodi | Sabab | Qayta urinish |
|---|---|---|
| `40P01` | Deadlock aniqlandi | Ha, 3 marta |
| `40001` | Serialization failure (Refund) | Ha, 3 marta |

---

## Ishga tushirish

### Talablar

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)

### Bosqichlar

**1. PostgreSQL ni ishga tushirish**

```bash
docker-compose up -d
```

Bu `localhost:5433` portida `billing_dev` database si bilan PostgreSQL container ni ishga tushiradi.

**2. Loyihani ishga tushirish**

```bash
dotnet run --project src/Billing.API/Billing.API.csproj
```

Ilova birinchi marta ishga tushganda avtomatik ravishda:
- Barcha migration larni qo'llaydi
- Sinov uchun ikki account yaratadi:

| AccountId | Boshlang'ich balans |
|---|---|
| `A123` | `500.00 USD` |
| `A456` | `1000.00 USD` |

**3. Swagger UI**

```
http://localhost:5156/swagger
```

---

## Endpoint lar

### `POST /api/charge` — Hisobdan pul yechish

Accountdan mablag' yechadi. Bir xil `externalTransactionId` bilan qayta yuborilsa, idempotent javob qaytaradi.

#### So'rov (Request body)

```json
{
  "accountId": "A123",
  "amount": 150.75,
  "currency": "USD",
  "externalTransactionId": "EXT-999-001"
}
```

| Maydon | Turi | Tavsif |
|---|---|---|
| `accountId` | `string` | Pul yechiladigan account identifikatori |
| `amount` | `decimal` | Yechilishi kerak bo'lgan musbat miqdor |
| `currency` | `string` | Valyuta kodi (masalan, `USD`, `EUR`) |
| `externalTransactionId` | `string` | Idempotency kaliti — tizimingiz tomonidan yaratilgan noyob ID |

#### Muvaffaqiyatli javob — `200 OK`

```json
{
  "ledgerEntryId": 1,
  "accountId": "A123",
  "newBalance": 349.25,
  "currency": "USD",
  "externalTransactionId": "EXT-999-001",
  "createdAt": "2026-02-22T10:00:00Z",
  "idempotent": false
}
```

| Maydon | Tavsif |
|---|---|
| `ledgerEntryId` | Yaratilgan ledger yozuvi ID si |
| `newBalance` | Amal bajarilgandan keyingi yangi balans |
| `idempotent` | `true` — takroriy so'rov; `false` — birinchi marta |

#### Xato javoblari

**`404 Not Found`** — account topilmadi:
```json
{ "error": "Account 'UNKNOWN' was not found." }
```

**`409 Conflict`** — mablag' yetarli emas:
```json
{
  "error": "Insufficient funds.",
  "currentBalance": 50.00,
  "requestedAmount": 150.75
}
```

---

### `POST /api/refund` — Mablag' qaytarish

Avvalgi charge ga to'liq yoki qisman refund qiladi. Bir xil `externalTransactionId` bilan qayta yuborilsa, idempotent javob qaytaradi.

**Qisman refund qo'llab-quvvatlanadi:** Bitta charge uchun bir nechta qisman refund qilish mumkin, lekin jami qaytarilgan miqdor asl charge miqdoridan oshmasligi kerak.

#### So'rov (Request body)

```json
{
  "originalTransactionId": "EXT-999-001",
  "amount": 50.00,
  "currency": "USD",
  "externalTransactionId": "REF-999-001"
}
```

| Maydon | Turi | Tavsif |
|---|---|---|
| `originalTransactionId` | `string` | Qaytarilishi kerak bo'lgan asl charge ning `externalTransactionId` si |
| `amount` | `decimal` | Qaytariladigan musbat miqdor (to'liq yoki qisman) |
| `currency` | `string` | Asl charge currency bilan mos kelishi shart |
| `externalTransactionId` | `string` | Ushbu refund uchun noyob idempotency kaliti |

#### Muvaffaqiyatli javob — `200 OK`

```json
{
  "ledgerEntryId": 2,
  "accountId": "A123",
  "refundedAmount": 50.00,
  "newBalance": 399.25,
  "currency": "USD",
  "originalTransactionId": "EXT-999-001",
  "externalTransactionId": "REF-999-001",
  "createdAt": "2026-02-22T10:05:00Z",
  "idempotent": false
}
```

| Maydon | Tavsif |
|---|---|
| `refundedAmount` | Qaytarilgan miqdor |
| `newBalance` | Refund dan keyingi yangi balans |
| `originalTransactionId` | Refund qilingan asl charge ID si |
| `idempotent` | `true` — takroriy so'rov; `false` — birinchi marta |

#### Xato javoblari

**`404 Not Found`** — asl transaction topilmadi:
```json
{ "error": "Asl transaction 'EXT-NONEXISTENT' topilmadi yoki u charge turi emas." }
```

**`422 Unprocessable Entity`** — refund miqdori limitdan oshdi:
```json
{
  "error": "Refund amount exceeds the refundable limit.",
  "originalAmount": 150.75,
  "alreadyRefunded": 150.75,
  "requestedRefund": 1.00,
  "maxRefundable": 0.00
}
```

**`422 Unprocessable Entity`** — currency mos kelmadi:
```json
{
  "error": "Currency mismatch.",
  "originalCurrency": "USD",
  "requestedCurrency": "EUR"
}
```

---

## HTTP file orqali sinash

Loyihada `src/Billing.API/Billing.API.http` fayli mavjud bo'lib, barcha scenario larni tayyor holda o'z ichiga oladi.

### Tavsiya etilgan usul — Visual Studio

Visual Studio 2022 da `.http` fayllarni to'g'ridan-to'g'ri ochib, har bir so'rov yonidagi **"Send Request"** tugmasi orqali yuborish mumkin. Hech qanday qo'shimcha o'rnatma talab qilinmaydi.

### Muqobil usul — VS Code

VS Code da **REST Client** kengaytmasini o'rnatib, `.http` faylini ochib, `Send Request` tugmasi orqali foydalanish mumkin.

```
Kengaytma: humao.rest-client
```

### Fayl ichidagi scenario lar

| # | Tavsif | Kutilgan natija |
|---|---|---|
| 1 | Charge — muvaffaqiyatli | `200 OK`, `idempotent: false` |
| 2 | Bir xil charge qayta yuborish | `200 OK`, `idempotent: true` |
| 3 | Charge — mablag' yetarli emas | `409 Conflict` |
| 4 | Charge — account topilmadi | `404 Not Found` |
| 5 | Refund — qisman qaytarish | `200 OK`, `idempotent: false` |
| 6 | Bir xil refund qayta yuborish | `200 OK`, `idempotent: true` |
| 7 | Refund — qolgan miqdorni to'liq qaytarish | `200 OK` |
| 8 | Refund — to'liq qaytarilgandan keyin urinish | `422 Unprocessable Entity` |
| 9 | Refund — currency mos kelmadi | `422 Unprocessable Entity` |
| 10 | Refund — asl transaction topilmadi | `404 Not Found` |

> **Eslatma:** Scenario lar ketma-ket bajarilishi uchun yuqoridan pastga qarab yuborilishi tavsiya etiladi. Chunki 5–8 scenario lar 1-scenario da yaratilgan charge ga bog'liq.
