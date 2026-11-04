# PlaceOrder — ghid pentru echipă

Acest document explică implementarea adăugată în Sprint 3 pentru plasarea unei comenzi. Scopul este ca un membru nou al echipei să poată înțelege rapid fluxul, fișierele importante și modul de testare.

## 1. Ce problemă rezolvă

Un student poate trimite o comandă pentru un meniu existent pentru data
respectivă (meniurile sunt create prin fluxul DailyMenus). API-ul verifică:

1. dacă încă se poate comanda pentru data respectivă;
2. dacă studentul nu are deja o comandă activă în acea zi;
3. dacă preparatele există și sunt active;
4. dacă preparatele apar pe meniul zilei și mai au porții;
5. dacă slotul de ridicare există și mai are capacitate.

Dacă toate verificările trec, API-ul creează comanda, scade porțiile disponibile și rezervă un loc în slot. Modificările sunt salvate prin același `UnitOfWork`.

## 2. Endpointul

### Request

```http
POST /api/v1/orders
Content-Type: application/json
```

```json
{
  "studentId": "11111111-1111-1111-1111-111111111111",
  "menuDate": "2026-11-02",
  "pickupStart": "12:00:00",
  "lines": [
    {
      "menuItemId": "22222222-2222-2222-2222-222222222222",
      "quantity": 1
    }
  ]
}
```

`pickupStart` identifică slotul după ora de început. În acest moment răspunsul nu returnează ora de sfârșit, deoarece slotul este identificat suficient prin start în domeniul existent.

### Răspuns de succes

```http
201 Created
Location: /api/v1/orders/{orderId}
```

```json
{
  "id": "…",
  "studentId": "11111111-1111-1111-1111-111111111111",
  "menuDate": "2026-11-02",
  "pickupStart": "12:00:00",
  "lines": [
    {
      "menuItemId": "22222222-2222-2222-2222-222222222222",
      "quantity": 1
    }
  ]
}
```

## 3. Fluxul intern

Fluxul urmează arhitectura CQRS existentă:

```text
HTTP request
    ↓
PlaceOrderRequest.ToCommand()
    ↓
PlaceOrderHandler
    ├── verifică cutoff-ul prin CanteenClock
    ├── încarcă DailyMenu
    ├── verifică existența unei comenzi active
    ├── verifică preparatele, stock-ul și slotul
    ├── creează Order prin Order.Place(...)
    ├── rezervă porțiile și slotul
    ├── adaugă Order prin IOrderRepository
    └── salvează prin IUnitOfWork
    ↓
PlaceOrderResponse
```

Endpointul nu accesează repository-uri și nu aplică reguli de business. Handlerul orchestrează use case-ul, iar `Order` și `DailyMenu` modifică starea internă.

Fișierele principale sunt:

| Zonă | Fișier |
|---|---|
| Rută și mapare HTTP | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderEndpoint.cs` |
| Contract request | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderRequest.cs` |
| Command | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderCommand.cs` |
| Handler | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderHandler.cs` |
| Contract response | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderResponse.cs` |
| Repository contract | `src/CampusCanteen.Domain/Orders/IOrderRepository.cs` |
| Repository EF Core | `src/CampusCanteen.Infrastructure/Persistence/Repositories/EfOrderRepository.cs` |
| Configurare EF Core | `src/CampusCanteen.Infrastructure/Persistence/Configurations/OrderConfiguration.cs` și `OrderLineConfiguration.cs` |
| Înregistrare DI | `src/CampusCanteen.Api/Program.cs` și `OrdersHandlers.cs` |

## 4. Reguli și erori

| Situație | Cod | HTTP |
|---|---|---:|
| Ora locală a trecut de cutoff-ul de 10:00 | `Order.OrdersClosed` | 422 |
| Meniul nu există pentru data cerută | `DailyMenu.NotFound` | 404 |
| Studentul are deja o comandă activă în ziua respectivă | `Order.AlreadyExists` | 409 |
| Preparatul nu există | `DailyMenu.UnknownMenuItem` | 422 |
| Preparatul este inactiv | `MenuItem.Inactive` | 422 |
| Preparatul nu apare pe meniul zilei | `DailyMenu.ItemNotOnMenu` | 422 |
| Nu mai sunt suficiente porții | `DailyMenu.SoldOut` | 409 |
| Slotul nu există | `PickupSlot.NotFound` | 422 |
| Slotul este plin | `PickupSlot.Full` | 409 |
| Datele structurale sunt invalide | coduri de validare din `Order`/`DailyMenu` | 400 |

Erorile sunt mapate în `ProblemDetails`, iar codul este disponibil în extensia JSON `code`.

## 5. Persistența și regula unei comenzi active

Au fost adăugate tabelele `Orders` și `OrderLines`. Relația este:

```text
Order 1 ─── * OrderLine
```

Relația este configurată cu ștergere în cascadă: dacă o comandă este ștearsă
intern în cadrul unui use case viitor, liniile sale sunt șterse automat de EF
Core. În prezent nu există endpoint `DELETE /orders/{id}`, handler sau
repository `DeleteAsync` pentru comenzi, deci această regulă nu reprezintă o
funcționalitate disponibilă prin API.

Pentru regula R11 există un index unic filtrat pe:

```text
(StudentId, MenuDate) WHERE Status <> Cancelled
```

Handlerul verifică regula înainte de modificare pentru un mesaj clar (`Order.AlreadyExists`), iar indexul o protejează și în cazul unor cereri concurente. Nu există încă retry automat pentru conflicte; acesta rămâne muncă viitoare împreună cu testul de concurență.

Schema este creată prin `EnsureCreated`, ca în restul proiectului. Nu se rulează migrații pentru această schimbare; orice migrație viitoare este responsabilitatea lui M1.

## 6. Testare

Testele pentru handler folosesc:

```text
tests/CampusCanteen.Api.Tests/Features/Orders/PlaceOrder/
```

Testele de integrare folosesc HTTP real și SQLite in-memory:

```text
tests/CampusCanteen.Api.IntegrationTests/Features/Orders/PlaceOrder/
```

Sunt acoperite:

- comandă după cutoff;
- preparat necunoscut;
- student cu comandă activă;
- plasare validă și rezervare de stock;
- stock insuficient;
- persistența comenzii în baza de date.

Comenzile de verificare:

```powershell
dotnet build
dotnet test
```

Pentru testele dedicate:

```powershell
dotnet test --filter "FullyQualifiedName~PlaceOrder"
```

În colecția Postman există folderul `Orders`, cu requesturi pentru succes, stock insuficient și student duplicat:

```text
postman/CampusCanteen.postman_collection.json
```

## 7. Ce urmează

Sprintul 3 extinde fluxul cu două comenzi separate:

- `POST /api/v1/orders/{id}/cancel` anulează o comandă plasată înainte de cutoff și eliberează porția și locul din slot;
- `POST /api/v1/orders/{id}/pickup` marchează comanda ca ridicată în ziua meniului.
- `POST /api/v1/orders/{id}/no-show` marchează comanda ca `NoShow` după terminarea slotului, fără să elibereze porția sau locul rezervat.

`PlaceOrder` reia o singură dată fluxul complet după un conflict de concurență, resetând starea urmărită de unit of work. Dacă a doua încercare pierde cursa, răspunsul rămâne `409 Concurrency.Conflict`.

Lista comenzilor studentului, raportarea zilnică, forecast-ul AI și testul de load pentru concurență rămân slice-uri separate pentru sprinturile următoare. Logica rămâne în handlers și domeniu, nu în endpointuri.
