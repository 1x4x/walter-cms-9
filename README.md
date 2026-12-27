# Walter CMS

Walter is a dark-mode page builder built with C# and Blazor Interactive Server on .NET 10. Drag content into columns, customize the shared header, and preview pages at desktop or phone width. The entire site saves to one JSON file.

![Walter page builder showing the Summit sample site, page list, and draggable parts](docs/screenshots/builder.png)

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run

```sh
git clone https://github.com/1x4x/walter-cms-9.git
cd walter-cms-9
dotnet run --launch-profile http
```

Open the [public website](http://localhost:5216/) to see the first page as a visitor. The homepage and all published page URLs stay free of editing controls, even while signed in.

### Admin access

1. Open [Admin](http://localhost:5216/admin) on this computer. On the first local development run, choose and confirm a password of 12 to 256 characters. The CMS stores a password hash in `Data/admin.hash`.
2. Sign in at `/admin` to edit the site or manage orders. Use **Save changes** to publish edits.
3. **Sign out** returns you to the public site. The browser remembers your sign-in for one year, with automatic renewal during continued use. Sign out on shared devices. To preserve sign-ins across restarts, retain the private Data/AdminSessions folder and ASP.NET Core Data Protection keys. Clearing cookies or changing the password requires signing in again.

> [!IMPORTANT]
> For deployment, use HTTPS and set a strong server-side `Admin__Password` before starting the app. It overrides the local password. Keep the runtime Data folder outside the web root. Only the site content snapshot belongs in Git. Never commit admin credentials, sessions, orders or messages. Leave `Admin__AllowLocalSetup` disabled and use the Production environment on a hosted site. Local password creation and local HTTP sign-in are for direct localhost development only.

## Build a page

1. Select **New page**, enter a name, and choose a layout. Leave **Show in navigation menu** checked to add a menu link, or uncheck it for a public page accessible by direct link. Open **Page settings** to copy the public URL or change menu visibility later. Select **Save changes** to publish.
2. Drag a part into the full-width area or a column. Drop it on another part to insert it before that part. You can also click a part in the sidebar and then click its destination.
3. Click content to edit it. Use the grip to move it and the trash icon to remove it.
4. Check the mobile view and **Preview**, then select **Save changes**. Reload the visitor page to see the saved version.

![Layout picker showing narrow left, narrow right, three equal columns, and one column](docs/screenshots/layouts.png)

Use **Layout** to change an existing page. **One column** creates a single full-width drop area. Switching to it keeps full-width parts first, then appends each column from left to right. Switching back leaves those parts in the full-width area until you move them. Switching from three columns to two moves the third column's content to the end of the second.

## Edit the shared header

| Logo | Navigation |
| --- | --- |
| ![Logo editor with image preview, brand name and upload controls](docs/screenshots/logo.png) | ![Navigation editor showing link order and menu color pickers](docs/screenshots/navigation.png) |
| Select a logo from the logo library, upload a PNG, JPEG or WebP up to 1 MB, enter an HTTPS image URL, or use text alone. New uploads join the logo library when applied. Preview, replace, or delete the logo. | Add internal pages or HTTPS links, rename and reorder items, and change the text, background, and border colors. |

Header edits apply to all pages. Select **Save changes** to persist them.

## Markdown tables

The sidebar includes headings, text, images, buttons, banners, quotes, dividers, spacers, and tables. Drag **Table** onto a page and click it to edit the Markdown. Paste the rows directly without code fences.

```markdown
| Product Name | Price | Stock Status | Category |
|--------------|------:|--------------|----------|
| Wireless Mouse | $29.99 | In Stock | Electronics |
| Bluetooth Keyboard | $79.99 | Low Stock | Electronics |
| USB-C Cable | $12.99 | Out of Stock | Accessories |
| Laptop Stand | $45.00 | In Stock | Furniture |
```

Use `:---`, `:---:`, or `---:` in the separator row for left, center, or right alignment. The preview updates as you type. Wide tables scroll horizontally in narrow columns.

![Markdown table editor showing product rows and the rendered preview](docs/screenshots/table.png)

## Storage and backups

- This repository includes a snapshot of `Data/site.json`. Saving in the editor updates that tracked file. Review changes before pushing. It includes pages, links, header colors, Markdown, and uploaded images. Back up this file before moving or replacing the app.
- Git and publish output exclude local site data. To migrate a site, copy the file separately into the destination's writable `Data` directory.
- Run a single application instance per data directory. If another session saves first, Walter blocks the stale save. Copy your pending edits before reloading.

## Credits

[Markdig](https://github.com/xoofx/markdig) renders Markdown tables with raw HTML disabled. Icons come from [Lucide](https://lucide.dev/) ([license](wwwroot/lucide-license.txt)). Sample photographs come from Unsplash ([mountains](https://images.unsplash.com/photo-1464822759023-fed622ff2c3b) and [lake](https://images.unsplash.com/photo-1470770841072-f978cf4d019e)).

## Reuse images and banners

Click a column image or banner to edit it. Set **Banner height (px)** for an individual banner or choose **Reset to auto**. Text can expand the banner to avoid clipping on narrow screens. Banners and content images have separate libraries. Upload a PNG, JPEG or WebP up to 1 MB, choose a thumbnail from **Image library** or **Banner library**, or enter a URL. Selecting an image preserves the image description or the banner headline and subtitle. Choose **Apply** and **Save changes** to keep uploads in their respective libraries, even after replacing or removing a banner. Cancel discards pending uploads. URL-only images are not copied into the library.

The first save imports existing embedded image and banner uploads into the library. Use only the updated editor to save this file because older versions do not preserve library entries.

## Change the accent color

Under **Website**, select **Accent color** to preview a new color on buttons, navigation indicators, editor highlights and the built-in mountain logo. Uploaded logos keep their original colors. Use the reset arrow to return to teal, then **Save changes** to persist your choice.

## Projects

Open **Website → Manage projects** to add, edit, reorder, or remove projects. Each entry supports a name, summary, full description, technologies, cover from the shared image library, and optional HTTPS links to a live site and source code.

In **Add project** or **Edit project**, click a thumbnail in **Image library** to preview a cover. **Remove cover** leaves the upload available for reuse.

Drag **Projects** to a column or full-width area. Cards appear side by side and wrap to fit the available space. All instances show the same collection. Removing the page part leaves the projects intact. Click **Save changes** to publish. Click a project to open its details without leaving the page. Press Escape, click outside, or use the close button to return to the list.

### Filter projects by technology

Enter comma-separated technologies such as `C#, Blazor, SQL` when adding or editing a project. Each Projects part starts on **All projects**, including projects without tags. Select a technology above the cards to show exact matches regardless of capitalization. Select **All projects** to clear the filter. Filtering does not change saved content.

## Portfolio Home

Drag **Home** from Page parts into the full-width area. This adds the [Home section from Walter’s portfolio](https://github.com/1x4x/walters-portfolio-csharp/blob/bb2e82035ffb408e956b96c8ef534312f3b7e0ac/Views/Home/Index.cshtml). Click it to edit the introduction, portrait, statistics and destinations. The default uses the original blue. Enable **Use site accent** to match your theme.

![Portfolio Home with Walter’s introduction, statistics and circular image](docs/screenshots/home.png)

The portrait is hidden below 992 pixels of available width. View My Work finds a Projects part on this page, then another page with Projects, then the 1x4x GitHub profile. Get In Touch uses the Contact page or the #contact anchor. Override either destination using a local path, HTTPS URL or anchor.

The bundled Inter font is distributed under the [SIL Open Font License](wwwroot/inter-license.txt).

## Experience

Drag **Experience** into the full-width area or a column, then click the timeline to edit it. Each part starts with the three sample roles from the [portfolio Experience section](https://github.com/1x4x/walters-portfolio-csharp/blob/bb2e82035ffb408e956b96c8ef534312f3b7e0ac/Views/Home/Index.cshtml#L203-L234). Replace them with your own job titles, companies, date ranges and descriptions before publishing. Use the move buttons to order roles. Each timeline has its own heading, subtitle, roles and accent preference.

![Experience timeline with three sample roles](docs/screenshots/experience.png)

## Contact

Drag **Contact** into the page and click it to change the heading, subtitle, email link, GitHub link and accent. The Home part automatically targets the Contact section on the same page unless you specify a destination. Preview tests the form without sending or storing the submission.

![Contact cards and message form](docs/screenshots/contact.png)

Visitor submissions are saved as separate JSON files in `Data/Messages` by default. These contain personal information. Keep the directory private and remove messages when no longer needed. The email card opens the visitor’s mail app independently of the form.

For Discord delivery, set the server environment variable `Contact__DiscordWebhook` to a Discord webhook URL and restart the app. Keep the secret out of source control. With this enabled, messages go to Discord only. Failed deliveries show an error. Contact icons are from [Font Awesome Free](wwwroot/fontawesome-license.txt).

## About

Drag **About** into a page to add the two cards from the [portfolio About section](https://github.com/1x4x/walters-portfolio-csharp/blob/bb2e82035ffb408e956b96c8ef534312f3b7e0ac/Views/Home/Index.cshtml#L79-L118). Click either card to edit the heading, subtitle, card titles, biography, and checklist. Enter each paragraph or highlight on a separate line. Select **Use site accent** to match the site theme. The cards stack in narrow columns.

![About Me biography and highlights](docs/screenshots/about.png)

## Products, Catering and Food

These three page parts operate independently. Open the corresponding catalog under **Commerce**. The adjacent **Orders** link opens that catalog’s orders in a new tab.

| Page part | Catalog | Visitor basket | Admin orders |
| --- | --- | --- | --- |
| Products | Products | Product Basket | `/admin/orders` |
| Catering | Catering Products | Catering Basket | `/admin/orders/catering` |
| Food | Food Products | Food Basket | `/admin/orders/food` |

Each catalog has its own currency, Stripe on/off switch, category filters and per-section product selections. Each catalog has its own image library. The server-side Stripe account is shared. Enabling Stripe for one catalog leaves the other two unchanged. Customers check out each basket separately. Ingredients are required for Catering and Food, appear on cards and in the detail view and basket, and are copied into the order at checkout.

Existing products and orders stay in their original locations. Catering and Food orders use `Data/Orders/Catering` and `Data/Orders/Food`. Use the latest editor to avoid losing newer catalog fields when saving.

### Set up a storefront

1. Open the relevant catalog under **Commerce**. Choose the shop currency (SEK by default) and add a name, price, category, description and optional image for each product. The price is the final amount. Include any applicable tax and delivery costs. Changing the currency does not convert prices.
2. Drag **Products**, **Catering**, or **Food** onto a page. Each placement shares the catalog and basket but has its own heading and product selection. Click **Choose products** on a part, switch to **Selected products**, check the items for that location and click **Apply**. Use **All products** to include future additions automatically. Select **Save changes**. Preview lets you test the basket without creating an order.
3. Open the saved visitor page, for example `/p/home`. Customers can filter categories, open product details, add products, change quantities and enter a delivery address. The basket stores IDs and quantities in the browser tab. Prices are checked on the server.
4. Open **Orders** at `/admin/orders` and expand an order to see its items, delivery address and email. Refresh for new orders. Record manual payment, change fulfillment status and enter a carrier or tracking number. Customer correspondence, shipping labels, carrier bookings and refunds are handled separately.

Orders are stored in `Data/Orders`, outside the public directory. Protect and back up the entire Data folder, including orders and contact messages. Use one app instance per folder. Do not mix editor versions.

![Checkout with sample delivery details](docs/screenshots/checkout.png)

![Choose products for one section](docs/screenshots/product-selection.png)

### Payments

Manual checkout is the default. It records an order without taking payment. The administrator arranges payment and delivery directly with the customer.

For [Stripe Checkout](https://docs.stripe.com/checkout/fulfillment), start with test credentials. Set these environment variables on the server and restart the app. Never commit secrets.

| Variable | Value |
| --- | --- |
| `Stripe__SecretKey` | Stripe secret API key for the desired mode |
| `Stripe__WebhookSecret` | Signing secret for this webhook endpoint |
| `Stripe__PublicUrl` | Public HTTPS origin without a path, or localhost in test mode |

Register `/stripe/webhook` in Stripe for `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `checkout.session.async_payment_failed`, and `checkout.session.expired`. Use the Stripe CLI to forward these events for local testing. In each chosen catalog, select **Enable Stripe payments** and save changes. Use a published visitor page for payment testing. Confirm webhook delivery before accepting live payments.

The app creates a pending order before redirecting to Stripe. Only a verified paid session matching the order, currency and total can mark it paid. Test payments cannot be shipped. Abandoned orders may remain pending until Stripe marks them expired. A shipping cancellation does not reverse a payment.

### Discord order notifications

Open **Commerce** and select **Products**, **Catering Products**, or **Food Products**. Each catalog has its own **Notify Discord** checkbox, off by default. Expand **Discord webhook**, paste a webhook URL from the destination Discord channel, and click **Save webhook**. Close the catalog and click **Save changes** in the builder to persist the checkbox.

The webhook URL is saved immediately in a private plaintext file under `Data/Webhooks`. Protect this folder and its backups. To supply the webhook through server configuration instead, set `Orders__Products__DiscordWebhook`, `Orders__Catering__DiscordWebhook`, or `Orders__Food__DiscordWebhook`. Server settings override file settings. The Contact form webhook is independent.

A newly saved order triggers one background delivery attempt with the shop, order number, quantity, total, currency, and payment status. Customer details are omitted. Stripe notifications indicate pending payment, including for abandoned checkouts. Check payment in Orders before shipping. Payment and shipping updates do not send new order alerts. Failed deliveries are logged without URLs and do not block checkout. The queue is in memory and does not retry.

### Catalog images

In Products, Catering Products or Food Products, open **Add product** or edit an item. Upload a PNG, JPEG or WebP up to 1 MB, or select a thumbnail from that catalog’s image library. **Apply** keeps the selected upload in the library. **Save changes** persists the catalog and images. Removing a cover leaves the saved image available for reuse.

### Order images

In Product Orders, Catering Orders or Food Orders, expand an order and select **Add image** or **Edit image**. Upload one PNG, JPEG or WebP up to 1 MB or select an existing library image. Select **Save image** to store the attachment immediately. To delete it, use **Remove image** and then **Save image**. A new order upload remains private to that order and does not change the public catalog or shared library.

### Quantities and included VAT

Use the quantity field or plus and minus buttons to choose 1–99 units per item. The remove button deletes a line. Each catalog has an editable default VAT rate. The initial examples are 25% for Products, 12% for Catering and 6% for takeaway Food. Check rates before selling. These are configurable assumptions, with no automatic classification or jurisdiction lookup. In the item editor, leave VAT blank to inherit the catalog rate or enter an override, including zero.

Prices include VAT. For each rate the basket calculates the VAT portion as gross × rate / (100 + rate), rounded to two decimals. The breakdown does not increase the checkout total. New orders retain the rate on each line. Older orders without saved rates keep their original totals.

![Food basket with seven pizzas and included VAT](docs/screenshots/basket.png)

### Timed campaigns

Edit an item in Products, Catering or Food and select **+ Add campaign**. The first suggestion is 10 units of the catalog currency off for seven days. Choose an amount off (amber), a percentage off (purple), or a special unit price (pink). Each active offer has a label, the regular and discounted prices, and a countdown.

Leave the start blank to begin when you click **Apply**, or enter a start date and time in UTC. Set the duration in days and enter the previous 30-day low manually if needed. Add more campaigns to the same item to schedule future offers. Use **Save changes** to publish. Removing a campaign and saving ends it.

Overlapping offers use the lowest active unit price without stacking. The next eligible offer takes over automatically. If the price changes during checkout, customers must review the revised total before placing an order. Existing orders retain their recorded prices.

### Sales and quick campaigns

Open **Sales & campaigns** under Commerce. Choose Products, Catering or Food and the last 7, 30 or 90 days. The report uses order creation dates and compares units with the preceding period of equal length. It counts paid orders in the current catalog currency, excluding tests and cancellations. Mark manual payments received in Orders to include them. Sales include VAT. Refunds made outside the CMS are not automatically deducted.

Sort by units, gross sales or the biggest drop in units. Check individual items or select up to three eligible bestsellers. Choose an amount or percentage off and a duration. The preview shows each sale price and the percentage increase in volume needed to match regular-price revenue. Review costs separately before deciding. Existing campaign overlaps are skipped.

Click **Apply campaign** and **Save changes**. The **On offer** column counts discounted units using the regular price captured on new orders. Older orders still contribute to total sales but lack this comparison.

### Image folders

Banner, content image, logo, product, catering and food editors each show their own uploads. **Save changes** writes images into `Data/Images/Banners`, `Data/Images/Content`, `Data/Images/Logos`, `Data/Images/Products`, `Data/Images/Catering` and `Data/Images/Food`. Identical uploads are reused within a folder. The same file can be uploaded independently to another folder.

The CMS rebuilds missing files from the site JSON at startup. Existing uploaded logos and catalog covers are sorted by their current use. The next editor save records this organization. Images still used in page content or projects remain available there. External URLs and bundled sample images keep their existing paths. Order attachments remain private to their orders.

### Gallery page part

Drag **Gallery** onto a page, click **Add gallery photos**, and upload up to 30 PNG, JPEG or WebP files at a time (1 MB each). Choose photos from the dedicated gallery library, add optional captions and use the arrows to reorder. Removing a photo from one gallery keeps it available for reuse. Click **Apply**, then **Save changes**. The CMS writes files to `Data/Images/gallery` and keeps the originals in the site JSON.

Visitors can click a photo to enlarge it, browse with the arrow keys and press Escape to close. Link to the first gallery on the home page with `/#gallery`, or append `#gallery` to another page’s public URL.

### Dagens Lunch

Drag **Dagens Lunch** onto a page. Choose a permanent list of dishes or a dated Monday–Friday calendar. In calendar mode, use the arrows to change weeks and select a date to enter up to ten dishes with prices in kronor. Blank rows are hidden. Each date is independent and menus do not repeat. Visitors see the current Stockholm workday by default, or next Monday on weekends. Click the week heading to return to that date.

Edit the serving hours and bold footer shared across the menu. **Apply** and **Save changes** publish the menu. Switching modes retains both lists.
