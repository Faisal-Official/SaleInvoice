using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SalesInvoice.Data;
using SalesInvoice.DTOs;
using SalesInvoice.Models;

namespace SalesInvoice.Services
{
    public class InvoiceExportService
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public InvoiceExportService(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<byte[]> GeneratePdfAsync(List<InvoiceResponse> invoices, int format, string paper)
        {
            var company = await _context.CompanySettings.AsNoTracking().FirstOrDefaultAsync()
                ?? new CompanySetting { CompanyName = "Sales Invoice" };

            byte[]? logoBytes = null;
            if (!string.IsNullOrWhiteSpace(company.LogoPath))
            {
                var relativePath = company.LogoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
                var logoPath = Path.Combine(webRoot, relativePath);
                if (File.Exists(logoPath))
                    logoBytes = await File.ReadAllBytesAsync(logoPath);
            }

            var document = Document.Create(container =>
            {
                foreach (var invoice in invoices)
                {
                    container.Page(page =>
                    {
                        ConfigurePage(page, paper);
                        ComposeInvoice(page, invoice, company, format, logoBytes);
                    });
                }
            });

            return document.GeneratePdf();
        }

        public async Task<byte[]> ExportToPdfAsync(List<InvoiceResponse> invoices)
        {
            return await GeneratePdfAsync(invoices, 1, "A4");
        }

        public async Task<byte[]> ExportToExcelAsync(List<InvoiceResponse> invoices)
        {
            return await GenerateExcelAsync(invoices);
        }

        public async Task<byte[]> GenerateExcelAsync(List<InvoiceResponse> invoices)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Invoices");

            sheet.Cell(1, 1).Value = "Invoice Number";
            sheet.Cell(1, 2).Value = "Invoice Date";
            sheet.Cell(1, 3).Value = "Salesman";
            sheet.Cell(1, 4).Value = "Payment Method";
            sheet.Cell(1, 5).Value = "Created By";
            sheet.Cell(1, 6).Value = "Product/Size";
            sheet.Cell(1, 7).Value = "Brand";
            sheet.Cell(1, 8).Value = "Quantity";
            sheet.Cell(1, 9).Value = "Rate";
            sheet.Cell(1, 10).Value = "Amount";
            sheet.Cell(1, 11).Value = "Subtotal";
            sheet.Cell(1, 12).Value = "Discount";
            sheet.Cell(1, 13).Value = "Tax";
            sheet.Cell(1, 14).Value = "Grand Total";

            var header = sheet.Range(1, 1, 1, 14);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.LightBlue;
            header.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            var row = 2;
            foreach (var invoice in invoices)
            {
                foreach (var item in invoice.Items)
                {
                    sheet.Cell(row, 1).Value = invoice.InvoiceNumber;
                    sheet.Cell(row, 2).Value = invoice.InvoiceDate;
                    sheet.Cell(row, 3).Value = invoice.SalesManName;
                    sheet.Cell(row, 4).Value = invoice.PaymentMethodName;
                    sheet.Cell(row, 5).Value = invoice.CreatedByName;
                    sheet.Cell(row, 6).Value = item.ProductName;
                    sheet.Cell(row, 7).Value = item.BrandName;
                    sheet.Cell(row, 8).Value = item.Quantity;
                    sheet.Cell(row, 9).Value = item.Rate;
                    sheet.Cell(row, 10).Value = item.Amount;
                    sheet.Cell(row, 11).Value = invoice.SubTotal;
                    sheet.Cell(row, 12).Value = invoice.Discount;
                    sheet.Cell(row, 13).Value = invoice.Tax;
                    sheet.Cell(row, 14).Value = invoice.GrandTotal;
                    row++;
                }
            }

            sheet.RangeUsed()?.SetAutoFilter();
            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            await Task.CompletedTask;
            return stream.ToArray();
        }

        private static void ConfigurePage(PageDescriptor page, string paper)
        {
            var size = paper.Trim().ToLowerInvariant() switch
            {
                "a5" => PageSizes.A5,
                "thermal" => new PageSize(226.77f, 800f),
                _ => PageSizes.A4
            };

            page.Size(size);
            page.Margin(paper.Equals("thermal", StringComparison.OrdinalIgnoreCase) ? 10 : 20);
            page.DefaultTextStyle(x => x.FontSize(paper.Equals("thermal", StringComparison.OrdinalIgnoreCase) ? 8 : 10));
        }

        private static void ComposeInvoice(PageDescriptor page, InvoiceResponse invoice, CompanySetting company, int format, byte[]? logoBytes)
        {
            var accent = format switch
            {
                2 => Colors.Blue.Medium,
                3 => Colors.Green.Medium,
                _ => Colors.Black
            };

            page.Header().PaddingBottom(10).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Row(row =>
            {
                if (logoBytes != null)
                {
                    row.ConstantItem(92).Height(68).PaddingRight(18)
                        .AlignMiddle().AlignCenter()
                        .Image(logoBytes).FitArea();
                }

                row.RelativeItem().PaddingLeft(logoBytes == null ? 0 : 4).Column(column =>
                {
                    column.Item().Text(company.CompanyName)
                        .Bold().FontSize(format == 1 ? 20 : 21).FontColor(accent);

                    if (!string.IsNullOrWhiteSpace(company.Address))
                        column.Item().PaddingTop(3).Text(company.Address).FontSize(9);

                    if (!string.IsNullOrWhiteSpace(company.Phone) || !string.IsNullOrWhiteSpace(company.Email))
                        column.Item().PaddingTop(2).Text($"{company.Phone}  {company.Email}".Trim()).FontSize(9);
                });
            });

            page.Content().Column(column =>
            {
                column.Item().PaddingTop(10).Text($"INVOICE #{invoice.InvoiceNumber}").Bold().FontSize(16);
                column.Item().Text($"Date: {invoice.InvoiceDate:dd/MM/yyyy}");
                column.Item().Text($"Salesman: {invoice.SalesManName}");
                column.Item().Text($"Payment: {invoice.PaymentMethodName}");
                column.Item().Text($"Created By: {invoice.CreatedByName}");

                column.Item().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Size/Product");
                        header.Cell().Element(HeaderStyle).Text("Brand");
                        header.Cell().Element(HeaderStyle).Text("Qty");
                        header.Cell().Element(HeaderStyle).Text("Rate");
                        header.Cell().Element(HeaderStyle).Text("Amount");

                        static IContainer HeaderStyle(IContainer container)
                        {
                            return container.Background(Colors.Grey.Lighten3).BorderBottom(1).Padding(4);
                        }
                    });

                    foreach (var item in invoice.Items)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.ProductName);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.BrandName);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.Quantity.ToString());
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.Rate.ToString("N2"));
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.Amount.ToString("N2"));
                    }
                });

                column.Item().AlignRight().PaddingTop(10).Column(totals =>
                {
                    totals.Item().Text($"Subtotal: {invoice.SubTotal:N2}");
                    totals.Item().Text($"Discount: {invoice.Discount:N2}");
                    totals.Item().Text($"Tax: {invoice.Tax:N2}");
                    totals.Item().Text($"Grand Total: {invoice.GrandTotal:N2}").Bold();
                });

                if (!string.IsNullOrWhiteSpace(invoice.Remarks))
                    column.Item().PaddingTop(8).Text($"Remarks: {invoice.Remarks}");

                if (!string.IsNullOrWhiteSpace(company.TermsAndConditions))
                    column.Item().PaddingTop(12).Text("Terms & Conditions:").Bold().FontSize(9);
                if (!string.IsNullOrWhiteSpace(company.TermsAndConditions))
                    column.Item().Text(company.TermsAndConditions).FontSize(8);

                if (!string.IsNullOrWhiteSpace(company.WarrantyText))
                    column.Item().PaddingTop(6).Text($"Warranty: {company.WarrantyText}").FontSize(8);
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
        }
    }
}
