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

Open the [editor](http://localhost:5216/) or view the [sample homepage](http://localhost:5216/p/home). The first launch includes Home, About, and Contact pages. No database setup is required.

> [!IMPORTANT]
> Keep the app on localhost. Anyone who can reach the editor can change the site. Add server-side authentication and editor permissions before exposing it to a network.

## Build a page

1. Select **New page**, enter a name, and choose a layout. Walter adds the page to the navigation automatically.
2. Drag a part into the full-width area or a column. Drop it on another part to insert it before that part. You can also click a part in the sidebar and then click its destination.
3. Click content to edit it. Use the grip to move it and the trash icon to remove it.
4. Check the mobile view and **Preview**, then select **Save changes**. Reload the visitor page to see the saved version.

![Layout picker showing narrow left, narrow right, and three equal columns](docs/screenshots/layouts.png)

Use **Layout** to change an existing page. Switching from three columns to two moves the third column's content to the end of the second.

## Edit the shared header

| Logo | Navigation |
| --- | --- |
| ![Logo editor with image preview, brand name and upload controls](docs/screenshots/logo.png) | ![Navigation editor showing link order and menu color pickers](docs/screenshots/navigation.png) |
| Upload a PNG, JPEG, or WebP up to 1 MB, supply an HTTPS image URL, or use text alone. Preview, replace, or delete the logo. | Add internal pages or HTTPS links, rename and reorder items, and change the text, background, and border colors. |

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

- The first save creates `Data/site.json`. It includes pages, links, header colors, Markdown, and uploaded images. Back up this file before moving or replacing the app.
- Git and publish output exclude local site data. To migrate a site, copy the file separately into the destination's writable `Data` directory.
- Run a single application instance per data directory. If another session saves first, Walter blocks the stale save. Copy your pending edits before reloading.

## Credits

[Markdig](https://github.com/xoofx/markdig) renders Markdown tables with raw HTML disabled. Icons come from [Lucide](https://lucide.dev/) ([license](wwwroot/lucide-license.txt)). Sample photographs come from Unsplash ([mountains](https://images.unsplash.com/photo-1464822759023-fed622ff2c3b) and [lake](https://images.unsplash.com/photo-1470770841072-f978cf4d019e)).

## Reuse images and banners

Click a column image or banner to edit it. Both use the same library. Upload a PNG, JPEG or WebP up to 1 MB, choose a thumbnail from **Image library** or **Banner library**, or enter a URL. Selecting an image preserves the image description or the banner headline and subtitle. Choose **Apply** and **Save changes** to keep uploads in the shared library, even after replacing or removing a banner. Cancel discards pending uploads. URL-only images are not copied into the library.

The first save imports existing embedded image and banner uploads into the library. Use only the updated editor to save this file because older versions do not preserve library entries.

## Change the accent color

Under **Website**, select **Accent color** to preview a new color on buttons, navigation indicators, editor highlights and the built-in mountain logo. Uploaded logos keep their original colors. Use the reset arrow to return to teal, then **Save changes** to persist your choice.
