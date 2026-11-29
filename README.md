<div align="center">

# 💸 SpendWise

### A personal expense manager built with ASP.NET Core Razor Pages

Track what you spend, see where it goes, and stay under your monthly limit.<br>
Everything is processed on the server, stored in plain JSON, and validated on both sides of the wire.

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white)
![Razor Pages](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages-5C2D91)
![Storage](https://img.shields.io/badge/Storage-JSON-F7DF1E)
![Validation](https://img.shields.io/badge/Validation-Client%20%2B%20Server-success)

</div>

<table>
  <tr>
    <td align="center"><b>☀️ Light</b></td>
    <td align="center"><b>🌙 Dark</b></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/light.png" alt="SpendWise dashboard in light mode"></td>
    <td><img src="docs/screenshots/dark.png" alt="SpendWise dashboard in dark mode"></td>
  </tr>
</table>

## 📑 Table of contents

- [✨ Features](#-features)
- [🧰 Tech stack](#-tech-stack)
- [🚀 Quick start](#-quick-start)
- [🧠 How it works](#-how-it-works)
- [🛡️ Validation](#️-validation)
- [🗂️ Data storage](#️-data-storage)
- [📁 Project structure](#-project-structure)
- [🛠️ Customize it](#️-customize-it)
- [🗺️ Roadmap](#️-roadmap)
- [👩‍💻 Author](#-author)

## ✨ Features

| | Feature | Details |
| --- | --- | --- |
| ✏️ | **Full CRUD** | Add, edit and delete expenses with title, amount, category, date, type and notes |
| 🛡️ | **Double validation** | The same rules run in the browser (instant feedback) and on the server (the real guard) |
| 📊 | **Live dashboard** | Total spent, spending this month and transaction count with an essential / non-essential split |
| 🎯 | **Monthly limit** | Set a budget, watch the progress bar, and get a warning when you go over |
| 🍩 | **Category donut** | Spending by category, drawn as SVG on the server |
| 📈 | **6-month trend** | Essential vs. non-essential spending as smooth area lines |
| 🔎 | **Search, filter, sort** | By title, category, type and date range, with sorting by date or amount |
| 📤 | **CSV export** | Exports exactly what the current filters show, with spreadsheet formula-injection protection |
| 🧪 | **Sample data** | One click fills an empty list so you can explore right away |
| 🌗 | **Light and dark themes** | Your choice is remembered by the browser |
| 💾 | **JSON persistence** | Expenses, categories and settings all live in readable `.json` files |

## 🧰 Tech stack

- **Backend:** .NET 8, ASP.NET Core Razor Pages, C#
- **Views:** Razor with Tag Helpers (`asp-for`, `asp-validation-for`, `asp-page-handler`, `asp-route-id`, `asp-fragment`)
- **Validation:** Data Annotations on the server, jQuery Validation Unobtrusive on the client
- **Storage:** `System.Text.Json` reading and writing files in `Data/`
- **Frontend:** hand-written CSS (custom properties for theming) and a little vanilla JavaScript, no frontend framework

## 🚀 Quick start

**Prerequisite:** the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

```bash
git clone https://github.com/<your-username>/<your-repo>.git
cd <your-repo>
dotnet run
```

Open **http://localhost:5186** in your browser. The first run starts with an empty list, so press **Load sample data** to see the charts in action.

<details>
<summary>💡 Tips</summary>

- Use `dotnet watch` instead of `dotnet run` to restart automatically when you change code. The `Data` folder is excluded from the watcher, so saving an expense does not trigger a restart.
- Check your SDK with `dotnet --version`. If you only have a newer one (for example 9.x), change `TargetFramework` in `ExpenseManager.csproj` to match (`net9.0`).
- Prefer an IDE? Open `ExpenseManager.csproj` in Visual Studio 2022 and press `F5`, or open the folder in VS Code with the C# Dev Kit extension.

</details>

## 🧠 How it works

The whole app lives on a single page, `Pages/Index`. Each user action maps to a **page handler** in `Index.cshtml.cs`:

| Handler | HTTP | What it does |
| --- | --- | --- |
| `OnGet` | `GET` | Shows the dashboard and applies search, filters and sorting from the query string |
| `OnGetEdit(id)` | `GET` | Loads an expense into the form for editing |
| `OnGetExport` | `GET` | Downloads the currently filtered list as CSV |
| `OnPostSave` | `POST` | Validates, then **adds** (empty `Id`) or **updates** (existing `Id`) an expense |
| `OnPostDelete(id)` | `POST` | Deletes an expense |
| `OnPostLimit` | `POST` | Validates and saves the monthly limit |
| `OnPostSample` | `POST` | Loads sample data when the list is empty |

Here is what happens when you add an expense:

```mermaid
sequenceDiagram
    actor U as User
    participant B as Browser
    participant P as IndexModel (OnPostSave)
    participant S as ExpenseStore
    participant F as expenses.json

    U->>B: Fill in the form and press "Add expense"
    B->>B: jQuery Validation checks the fields
    B->>P: POST /?handler=Save (with anti-forgery token)
    P->>P: ModelState + extra server-side checks
    alt invalid
        P-->>B: Same page with error messages
    else valid
        P->>S: Add(expense)
        S->>F: Write JSON (via temp file)
        P-->>B: 302 Redirect to /
        B->>P: GET / (OnGet)
        P-->>B: Fresh list, charts and a success toast
    end
```

After every successful POST the page redirects (the **Post/Redirect/Get** pattern), so refreshing the browser never submits a form twice. Success messages travel through `TempData`.

The charts are built by `Services/Charts.cs`, which generates SVG markup in C#. The view inserts it with `@Html.Raw(...)`, so there is no charting library and no client-side chart code.

## 🛡️ Validation

Rules are declared **once** on the model:

```csharp
[Required(ErrorMessage = "Enter a title.")]
[StringLength(60, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 60 characters.")]
public string Title { get; set; } = "";

[Required(ErrorMessage = "Enter an amount.")]
[Range(0.01, 1000000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000,000.")]
public decimal? Amount { get; set; }
```

- **In the browser:** Tag Helpers turn these attributes into `data-val-*` HTML attributes, and jQuery Validation Unobtrusive shows errors before the form is sent.
- **On the server:** every POST handler checks `ModelState` again and adds extra rules (the category must exist, at most two decimal places, trimmed title length). The server never trusts the browser, so turning JavaScript off does not bypass anything.
- **Anti-forgery:** every form carries a token that Razor adds automatically; a POST without it is rejected with `400`.

## 🗂️ Data storage

Everything is stored as JSON in the `Data/` folder.

| File | Contents |
| --- | --- |
| `expenses.json` | Your expenses (created and updated by the app) |
| `categories.json` | Category names, icons and colors |
| `settings.json` | The monthly limit (created the first time you set one) |

```json
{
  "id": "5b0c6f0e-6d8a-4d3b-9a11-1c2f3a4b5c01",
  "title": "Grocery shopping",
  "amount": 54.2,
  "category": "Food",
  "date": "2026-11-24T00:00:00",
  "type": "essential",
  "notes": null
}
```

`ExpenseStore` guards access with a lock and writes through a temporary file, so a failed write can never leave a half-written `expenses.json` behind.

## 📁 Project structure

<details>
<summary>Click to expand</summary>

```
ExpenseManager/
├── Data/
│   ├── categories.json          Categories (name, icon, color)
│   ├── expenses.json            Expenses
│   └── settings.json            Monthly limit
├── Models/
│   ├── Expense.cs               Expense model + validation rules
│   ├── Category.cs
│   └── LimitInput.cs            Validated input for the monthly limit
├── Services/
│   ├── ExpenseStore.cs          JSON read/write for expenses
│   ├── CategoryStore.cs         JSON read for categories
│   ├── SettingsStore.cs         JSON read/write for the monthly limit
│   ├── Charts.cs                Builds the donut and trend SVG on the server
│   └── Format.cs                Money and date formatting helpers
├── Pages/
│   ├── Index.cshtml             The dashboard (markup + Tag Helpers)
│   ├── Index.cshtml.cs          PageModel with all the handlers
│   └── Shared/_Layout.cshtml    Sidebar and page shell
├── wwwroot/                     CSS, JavaScript, validation libraries
├── docs/screenshots/            README images
└── Program.cs                   Service registration and middleware pipeline
```

</details>

## 🛠️ Customize it

- **Add a category:** add an entry to `Data/categories.json` and restart the app.
- **Change a validation rule:** edit the attributes in `Models/Expense.cs`; the browser and server rules update together.
- **Add a field:** add a property to `Expense`, an input to the form in `Index.cshtml`, and it flows through validation and JSON storage automatically.
- **Change the look:** colors for both themes are CSS variables at the top of `wwwroot/css/site.css`.

> The request culture is fixed to `en-US` in `Program.cs`, so decimal separators and date parsing behave the same on any operating-system language. The theme choice is saved in the browser's `localStorage` because it is a UI preference, not application data.

## 🗺️ Roadmap

- [ ] Replace the JSON files with a database (SQLite + Entity Framework Core)
- [ ] User accounts, so everyone gets their own expenses
- [ ] Pagination for long expense lists
- [ ] Unit tests for the stores and page handlers
- [ ] Recurring expenses and per-category budgets

## 👩‍💻 Author

**Sepideh Pashayan**, Computer Engineering student

---

<div align="center">If you found this project useful, consider giving it a ⭐</div>
