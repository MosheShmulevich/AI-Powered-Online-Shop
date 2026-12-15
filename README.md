# TechZone

TechZone is an electronics store built for the *Introduction to Computer Communications* university project. It demonstrates how a browser, an ASP.NET Core MVC server, PostgreSQL and an external AI service work together, from product discovery through simulated checkout.

**Technology stack** — C# and .NET 10, ASP.NET Core MVC, Razor, Identity, Entity Framework Core, PostgreSQL with Npgsql, Bootstrap, JavaScript and the OpenAI Responses API.

## Store features

### Guests and customers

- Browse laptops, smartphones, headphones and monitors. The homepage counts active products directly from PostgreSQL.
- Search names, descriptions, specifications and categories. Filter by category, price, availability or active discount. Sort by price or by units sold through successful payments, regardless of delivery status.
- View product details, stock and discounted prices alongside the original prices. Guests can also use the shopping assistant.
- Register and confirm an account to shop. Customers can adjust cart quantities, remove items, use **Buy Now** without changing their cart, and view their own orders and delivery status.

### Administrators

- Create, edit and restock products. Hide and restore listings or permanently retire them from sale while preserving historical orders.
- Create and edit categories, manage prices and schedule discounts for up to seven days.
- View customers and their order histories. Review individual orders and update their status to Pending, Processing, Shipped or Delivered.

## AI shopping assistant

The browser sends a question and limited conversation context to `/Assistant/Ask`. For natural-language requests, the server sends the question and eligible catalog data to the OpenAI Responses API. It interprets the structured response, reloads the catalog and checks product IDs, prices, discounts, stock and specifications before returning up to three products.

Simple category comparisons such as **Compare two smartphones** run directly against the catalog. The assistant can also compare named products, answer follow-up questions and flag missing specifications. **Clear chat** resets the browser's conversation context.

API keys stay on the server. The assistant uses antiforgery protection, rate limits and timeouts. An API failure leaves the rest of the store available.

## Checkout and inventory

Payments are simulated. The checkout offers explicit success and failure actions and collects no card details.

The server checks the confirmed selection against current prices, discounts and availability. A changed quote requires another review. On success, a PostgreSQL transaction combines conditional stock reductions, order creation and applicable cart cleanup. A unique checkout token prevents a repeated confirmation from committing a second order or reducing stock twice. Failed payments leave inventory unchanged.

## Run locally

Use the .NET 10 SDK, a running PostgreSQL server and Visual Studio with ASP.NET web development support. For the command-line steps below, install the EF Core 10 CLI if needed.

1. Create an empty local PostgreSQL database named `TechZoneDB`. Give the development account permission to apply migrations in that database.
2. Open `AIPoweredOnlineShop.slnx` in Visual Studio. Right-click the **AIPoweredOnlineShop** project and select **Manage User Secrets**. Add the following settings to the local secrets file.

   | Setting | Value |
   | --- | --- |
   | `ConnectionStrings:TechZoneDB` | Your local PostgreSQL connection string |
   | `OpenAI:ApiKey` | Your OpenAI API key for AI-assisted requests |
   | `OpenAI:Model` | Optional model supporting Structured Outputs. Defaults to `gpt-4.1-mini` |

   Keep credentials out of tracked configuration, source files and browser code. The store runs without an OpenAI key.

3. From the repository root, run these commands in PowerShell. Skip the tool installation if EF Core 10 is already installed.

   ```powershell
   dotnet tool install --global dotnet-ef --version "10.*"
   dotnet dev-certs https --trust
   cd AIPoweredOnlineShop
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet restore
   dotnet ef database update
   dotnet run --launch-profile https
   ```

4. Open [TechZone on localhost](https://localhost:7021). For subsequent runs, you can also select the **https** profile in Visual Studio and press **F5**.

Migrations create the schema and four initial categories. Startup seeds 25 products only when the products table is empty and creates the `Customer` and `Administrator` roles if missing.

### Accounts and permissions

ASP.NET Core Identity stores users and role memberships in PostgreSQL. Registration assigns the Customer role and requires account confirmation before sign-in. Follow the confirmation link on the development registration confirmation page.

There is no default administrator account. To demonstrate `/Admin`, use an existing administrator or have the database administrator assign the Administrator role to a verified account through the Identity role membership table (`AspNetUserRoles`). Sign out and back in after a role change.

## Networking demonstration

Open the browser's **Developer Tools → Network** panel while using the HTTPS profile.

- **HTTP and HTTPS** — Inspect a catalog GET and a cart POST. The server redirects HTTP to HTTPS and requires HTTPS for checkout.
- **Cookies** — Identity uses an authentication cookie to recognize signed-in users across requests. The server checks roles and order ownership.
- **JSON and external APIs** — Ask “Which laptops have at least 16 GB RAM?” Inspect the POST to `/Assistant/Ask`, its JSON payload, response and HTTP status. The separate HTTPS request to OpenAI originates on the MVC server and stays outside the browser's network log.
