using System.Globalization;
using Flow.Core.Models;
using Flow.Core.Pricing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Flow.Infrastructure.Pdf;

/// <summary>Generowanie ofert PDF dla klienta oraz szczegółowych raportów kosztowych (wewnętrznych).</summary>
public sealed class PdfService
{
    private static readonly CultureInfo Pl = new("pl-PL");

    // Monochromatyczna paleta techniczna + akcenty semantyczne
    private const string Black = "#09090B";
    private const string White = "#FFFFFF";
    private const string SurfaceLight = "#F4F4F5";
    private const string SurfaceSubtle = "#FAFAFA";
    private const string BorderLight = "#E4E4E7";
    private const string TextPrimary = "#09090B";
    private const string TextMuted = "#52525B";
    private const string HeaderSubtle = "#E4E4E7";
    private const string GreenText = "#16A34A";
    private const string RedText = "#DC2626";
    private const string RedBg = "#FEF2F2";

    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public void GenerateClientPdf(Quote quote, QuoteCalculation calc, CompanySettings company, string outputPath)
    {
        EnsureDir(outputPath);
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.8f, Unit.Centimetre);
                page.PageColor(White);
                page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(9.5f).FontColor(TextPrimary));

                page.Header().Element(c => ComposeClientHeader(c, quote, company));
                page.Content().PaddingTop(14).Element(c => ComposeClientContent(c, quote, calc, company));
                page.Footer().Element(c => ComposeFooter(
                    c,
                    string.IsNullOrWhiteSpace(company.ClientPdfFooter)
                        ? "Wycena ma charakter informacyjny i nie stanowi oferty handlowej w rozumieniu Kodeksu Cywilnego."
                        : company.ClientPdfFooter));
            });
        }).GeneratePdf(outputPath);
    }

    public void GenerateInternalPdf(Quote quote, QuoteCalculation calc, CompanySettings company, string outputPath)
    {
        EnsureDir(outputPath);
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(White);
                page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(8.8f).FontColor(TextPrimary));

                page.Header().Element(c => ComposeInternalHeader(c, quote, company));
                page.Content().PaddingTop(10).Element(c => ComposeInternalContent(c, quote, calc));
                page.Footer().Element(c => ComposeFooter(c, "Dokument wewnętrzny – kalkulacja kosztów produkcji 3D"));
            });
        }).GeneratePdf(outputPath);
    }

    // =========================================================================
    // PDF DLA KLIENTA (100% MONOCHROMATYCZNY)
    // =========================================================================

    private static void ComposeClientHeader(IContainer container, Quote quote, CompanySettings company)
    {
        var addr = FormatAddress(company.Street, company.PostalCode, company.City);
        var contact = string.Join("  •  ", new[] { company.Phone, company.Email, company.Website }
            .Where(s => !string.IsNullOrWhiteSpace(s)));

        bool hasLogo = company.Logo is { Length: > 0 };
        bool hasCompanyText = !string.IsNullOrWhiteSpace(company.CompanyName)
                              || !string.IsNullOrEmpty(addr)
                              || !string.IsNullOrWhiteSpace(company.Nip)
                              || !string.IsNullOrEmpty(contact);
        bool hasLeftBlock = hasLogo || hasCompanyText;

        container.Column(col =>
        {
            if (hasLeftBlock)
            {
                col.Item().Row(row =>
                {
                    // Lewa strona: logo + dane firmy (bez pustego marginesu, gdy brak logo)
                    row.RelativeItem(3).Row(left =>
                    {
                        if (hasLogo)
                        {
                            var imgContainer = hasCompanyText
                                ? left.AutoItem().PaddingRight(12)
                                : left.AutoItem();
                            imgContainer.MaxWidth(96).MaxHeight(56).Image(company.Logo!).FitArea();
                        }

                        if (hasCompanyText)
                        {
                            left.RelativeItem().Column(c =>
                            {
                                if (!string.IsNullOrWhiteSpace(company.CompanyName))
                                    c.Item().Text(company.CompanyName).FontSize(14).Bold().FontColor(Black);
                                if (!string.IsNullOrEmpty(addr))
                                    c.Item().Text(addr).FontSize(8.5f).FontColor(TextMuted);
                                if (!string.IsNullOrWhiteSpace(company.Nip))
                                    c.Item().Text($"NIP: {company.Nip}").FontSize(8.5f).FontColor(TextMuted);
                                if (!string.IsNullOrEmpty(contact))
                                    c.Item().Text(contact).FontSize(8.5f).FontColor(TextMuted);
                            });
                        }
                    });

                    // Prawa strona: tytuł, numer zlecenia i daty
                    row.RelativeItem(2).AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text("WYCENA DRUKU 3D").FontSize(15).Bold().FontColor(Black);
                        c.Item().AlignRight().Text($"Nr zlecenia: {quote.Number}").FontSize(10.5f).SemiBold().FontColor(Black);
                        c.Item().PaddingTop(2).AlignRight().Text($"Data: {quote.CreatedAt:dd.MM.yyyy}").FontSize(8.5f).FontColor(TextMuted);
                        c.Item().AlignRight().Text($"Ważna do: {quote.ValidUntil:dd.MM.yyyy}").FontSize(8.5f).FontColor(TextMuted);
                    });
                });
            }
            else
            {
                // Brak danych firmy i logo — dokument wyrównany czysto na pełnej szerokości
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("WYCENA DRUKU 3D").FontSize(15).Bold().FontColor(Black);
                        c.Item().Text($"Nr zlecenia: {quote.Number}").FontSize(10.5f).SemiBold().FontColor(Black);
                    });
                    row.AutoItem().AlignRight().AlignBottom().Column(c =>
                    {
                        c.Item().AlignRight().Text($"Data: {quote.CreatedAt:dd.MM.yyyy}").FontSize(8.5f).FontColor(TextMuted);
                        c.Item().AlignRight().Text($"Ważna do: {quote.ValidUntil:dd.MM.yyyy}").FontSize(8.5f).FontColor(TextMuted);
                    });
                });
            }

            col.Item().PaddingTop(10).LineHorizontal(1.5f).LineColor(Black);
        });
    }

    private static void ComposeClientContent(IContainer container, Quote quote, QuoteCalculation calc, CompanySettings company)
    {
        container.Column(col =>
        {
            col.Spacing(14);

            // Klient + temat zlecenia (warunkowo — bez pustej lewej połowy gdy brak klienta)
            bool hasCustomer = quote.Customer != null;
            bool hasTitle = !string.IsNullOrWhiteSpace(quote.Title);

            if (hasCustomer || hasTitle)
            {
                col.Item().Background(SurfaceSubtle).Border(0.75f).BorderColor(BorderLight).Padding(10).Row(row =>
                {
                    if (hasCustomer)
                    {
                        var cust = quote.Customer!;
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("KLIENT / NABYWCA").FontSize(7.5f).Bold().FontColor(TextMuted);
                            c.Item().PaddingTop(3).Text(cust.Name).FontSize(10.5f).SemiBold().FontColor(Black);
                            if (!string.IsNullOrWhiteSpace(cust.ContactPerson))
                                c.Item().Text($"Osoba kontaktowa: {cust.ContactPerson}").FontSize(8.5f).FontColor(TextPrimary);
                            var addr = cust.AddressLine;
                            if (!string.IsNullOrWhiteSpace(addr))
                                c.Item().Text(addr).FontSize(8.5f).FontColor(TextMuted);
                            if (!string.IsNullOrWhiteSpace(cust.Nip))
                                c.Item().Text($"NIP: {cust.Nip}").FontSize(8.5f).FontColor(TextMuted);
                            var contact = string.Join("  •  ", new[] { cust.Email, cust.Phone }
                                .Where(s => !string.IsNullOrWhiteSpace(s)));
                            if (!string.IsNullOrEmpty(contact))
                                c.Item().Text(contact).FontSize(8.5f).FontColor(TextMuted);
                        });
                    }

                    if (hasTitle)
                    {
                        if (hasCustomer)
                        {
                            row.RelativeItem().PaddingLeft(12).AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Text("TEMAT ZLECENIA").FontSize(7.5f).Bold().FontColor(TextMuted);
                                c.Item().PaddingTop(3).AlignRight().Text(quote.Title).FontSize(10.5f).SemiBold().FontColor(Black);
                            });
                        }
                        else
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("TEMAT ZLECENIA").FontSize(7.5f).Bold().FontColor(TextMuted);
                                c.Item().PaddingTop(3).Text(quote.Title).FontSize(10.5f).SemiBold().FontColor(Black);
                            });
                        }
                    }
                });
            }

            // Tabela pozycji
            col.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(28);    // Lp.
                    cols.RelativeColumn(4.2f);  // Pozycja
                    cols.ConstantColumn(48);    // Szt.
                    cols.ConstantColumn(90);    // Cena jedn. netto
                    cols.ConstantColumn(94);    // Wartość netto
                });

                table.Header(h =>
                {
                    void HeaderCell(string text, bool right = false)
                    {
                        var cell = h.Cell().Background(Black).PaddingVertical(7).PaddingHorizontal(7);
                        var t = right ? cell.AlignRight().Text(text) : cell.Text(text);
                        t.FontSize(8.5f).SemiBold().FontColor(White);
                    }
                    HeaderCell("Lp.");
                    HeaderCell("Pozycja / opis");
                    HeaderCell("Szt.", right: true);
                    HeaderCell("Cena jedn. netto", right: true);
                    HeaderCell("Wartość netto", right: true);
                });

                for (int i = 0; i < calc.Items.Count; i++)
                {
                    var ic = calc.Items[i];
                    var bg = i % 2 == 1 ? SurfaceLight : White;

                    IContainer CellStyle(IContainer c) =>
                        c.Background(bg).BorderBottom(0.5f).BorderColor(BorderLight).PaddingVertical(8).PaddingHorizontal(7);

                    table.Cell().Element(CellStyle).Text($"{i + 1}.").FontColor(TextMuted);
                    table.Cell().Element(CellStyle).Column(c =>
                    {
                        c.Item().Text(ic.Item.Name).SemiBold().FontColor(Black);
                        if (!string.IsNullOrWhiteSpace(ic.Item.Description))
                            c.Item().PaddingTop(2).Text(ic.Item.Description).FontSize(8.5f).FontColor(TextMuted);
                        var mats = string.Join(", ", ic.Materials.Select(m => m.Name).Distinct());
                        if (!string.IsNullOrEmpty(mats))
                            c.Item().PaddingTop(3).Text($"Materiał: {mats}").FontSize(8).FontColor(TextMuted);
                        if (ic.DiscountPercent > 0)
                            c.Item().PaddingTop(2).Text($"Zawiera rabat ilościowy: -{ic.DiscountPercent:0.##}%").FontSize(8).FontColor(TextMuted);
                    });
                    table.Cell().Element(CellStyle).AlignRight().Text($"{ic.Quantity}");
                    table.Cell().Element(CellStyle).AlignRight().Text(Money(ic.UnitPriceNet));
                    table.Cell().Element(CellStyle).AlignRight().Text(Money(ic.NetTotal)).SemiBold().FontColor(Black);
                }
            });

            // Podsumowanie kwot + uwagi / warunki / przelew
            col.Item().ShowEntire().Row(row =>
            {
                bool hasNotes = !string.IsNullOrWhiteSpace(quote.Notes);
                bool hasTerms = !string.IsNullOrWhiteSpace(company.ClientPdfTerms);
                bool hasBank = !string.IsNullOrWhiteSpace(company.BankAccount);

                // Lewa strona: obecna zawsze (pusta lub z treścią), aby prawa kolumna była stabilnie dosunięta do prawej
                row.RelativeItem().PaddingRight(18).Column(c =>
                {
                    if (!hasNotes && !hasTerms && !hasBank)
                        return;

                    c.Spacing(8);
                    if (hasNotes)
                    {
                        c.Item().Column(s =>
                        {
                            s.Item().Text("UWAGI DO WYCENY").FontSize(7.5f).Bold().FontColor(TextMuted);
                            s.Item().PaddingTop(2).Text(quote.Notes).FontSize(8.8f).FontColor(TextPrimary);
                        });
                    }
                    if (hasTerms)
                    {
                        c.Item().Column(s =>
                        {
                            s.Item().Text("WARUNKI REALIZACJI").FontSize(7.5f).Bold().FontColor(TextMuted);
                            s.Item().PaddingTop(2).Text(company.ClientPdfTerms).FontSize(8.5f).FontColor(TextMuted);
                        });
                    }
                    if (hasBank)
                    {
                        c.Item().Column(s =>
                        {
                            s.Item().Text("DANE DO PRZELEWU").FontSize(7.5f).Bold().FontColor(TextMuted);
                            if (!string.IsNullOrWhiteSpace(company.BankName))
                                s.Item().PaddingTop(2).Text(company.BankName).FontSize(8.5f).FontColor(TextPrimary);
                            s.Item().PaddingTop(1).Text($"Nr konta: {company.BankAccount}").FontSize(8.5f).SemiBold().FontColor(Black);
                        });
                    }
                });

                // Prawa strona: stabilna tabela sumy po prawej krawędzi
                row.ConstantItem(225).Border(0.75f).BorderColor(BorderLight).Background(White).Column(box =>
                {
                    void SummaryRow(string label, string value, bool muted = false, bool bold = false)
                    {
                        box.Item().PaddingHorizontal(10).PaddingVertical(4.5f).Row(r =>
                        {
                            var l = r.RelativeItem().Text(label).FontSize(8.8f).FontColor(muted ? TextMuted : TextPrimary);
                            var v = r.AutoItem().Text(value).FontSize(8.8f).FontColor(muted ? TextMuted : Black);
                            if (bold) { l.SemiBold(); v.SemiBold(); } else { v.SemiBold(); }
                        });
                    }

                    SummaryRow("Suma pozycji netto:", Money(calc.ItemsNet));
                    if (calc.DiscountAmount > 0)
                    {
                        var discountLabel = calc.DiscountPercent > 0 ? $"Rabat ({calc.DiscountPercent:0.##}%):" : "Rabat:";
                        SummaryRow(discountLabel, $"-{Money(calc.DiscountAmount)}", muted: true);
                    }
                    if (calc.PackagingCost > 0)
                        SummaryRow("Pakowanie:", Money(calc.PackagingCost), muted: true);
                    if (calc.ShippingCost > 0)
                        SummaryRow("Wysyłka:", Money(calc.ShippingCost), muted: true);
                    if (calc.MinimumOrderSurcharge > 0)
                        SummaryRow("Dopłata do min. zamówienia:", Money(calc.MinimumOrderSurcharge), muted: true);

                    bool showVat = calc.VatRate > 0m;
                    if (showVat)
                    {
                        box.Item().PaddingHorizontal(10).LineHorizontal(0.75f).LineColor(BorderLight);
                        SummaryRow("Razem netto:", Money(calc.TotalNet), bold: true);
                        SummaryRow($"VAT ({calc.VatRate:0}%):", Money(calc.VatAmount), muted: true);
                    }

                    box.Item().Background(Black).PaddingHorizontal(10).PaddingVertical(9).Row(r =>
                    {
                        r.RelativeItem().Text(showVat ? "DO ZAPŁATY BRUTTO:" : "RAZEM DO ZAPŁATY:")
                            .FontSize(9.5f).Bold().FontColor(White);
                        r.AutoItem().Text(Money(showVat ? calc.TotalGross : calc.TotalNet))
                            .FontSize(11).Bold().FontColor(White);
                    });
                });
            });
        });
    }

    // =========================================================================
    // PDF WEWNĘTRZNY (SZCZEGÓŁOWY ROZKŁAD KOSZTÓW)
    // =========================================================================

    private static void ComposeInternalHeader(IContainer container, Quote quote, CompanySettings company)
    {
        string statusColor = quote.Status switch
        {
            QuoteStatus.Accepted => GreenText,
            QuoteStatus.Rejected => RedText,
            _ => TextPrimary
        };

        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Row(r =>
                    {
                        r.AutoItem().Background(Black).PaddingHorizontal(6).PaddingVertical(2.5f)
                            .Text("UŻYTEK WEWNĘTRZNY").FontSize(7.5f).Bold().FontColor(White);
                        if (!string.IsNullOrWhiteSpace(company.CompanyName))
                            r.AutoItem().PaddingLeft(8).AlignMiddle().Text(company.CompanyName).FontSize(9.5f).SemiBold().FontColor(TextMuted);
                    });
                    c.Item().PaddingTop(5).Text($"Kalkulacja zlecenia {quote.Number}").FontSize(15).Bold().FontColor(Black);
                    if (!string.IsNullOrWhiteSpace(quote.Title))
                        c.Item().Text(quote.Title).FontSize(9.5f).FontColor(TextMuted);
                });

                row.AutoItem().AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text($"Status: {quote.Status.ToPolish()}").FontSize(9).Bold().FontColor(statusColor);
                    if (quote.Customer != null && !string.IsNullOrWhiteSpace(quote.Customer.Name))
                        c.Item().AlignRight().Text($"Klient: {quote.Customer.Name}").FontSize(8.5f).FontColor(TextPrimary);
                    c.Item().AlignRight().Text($"Data: {quote.CreatedAt:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(TextMuted);
                });
            });
            col.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Black);
        });
    }

    private static void ComposeInternalContent(IContainer container, Quote quote, QuoteCalculation calc)
    {
        container.Column(col =>
        {
            col.Spacing(10);

            // Pasek KPI
            col.Item().Row(row =>
            {
                row.Spacing(8);
                void Kpi(string label, string value, string sub, string valueColor = TextPrimary)
                {
                    row.RelativeItem().Background(SurfaceLight).Border(0.75f).BorderColor(BorderLight).Padding(8).Column(c =>
                    {
                        c.Item().Text(label).FontSize(7.5f).Bold().FontColor(TextMuted);
                        c.Item().PaddingTop(2).Text(value).FontSize(12).Bold().FontColor(valueColor);
                        c.Item().PaddingTop(1).Text(sub).FontSize(7.5f).FontColor(TextMuted);
                    });
                }

                Kpi("KOSZT CAŁKOWITY", Money(calc.TotalCost), $"Produkcja: {Money(calc.ItemsCost)}");
                Kpi("CENA NETTO", Money(calc.TotalNet), $"Brutto ({calc.VatRate:0}%): {Money(calc.TotalGross)}", Black);
                Kpi("ZYSK NETTO", Money(calc.Profit), $"Rentowność: {calc.ProfitPercentOfNet:0.0}%", calc.Profit >= 0 ? GreenText : RedText);
                Kpi("PRODUKCJA", FormatHours(calc.TotalPrintHours), $"{calc.TotalPieces} szt. • {calc.TotalGrams:0.#} g • {calc.TotalEnergyKwh:0.00} kWh");
            });

            // Parametry globalne wyceny
            col.Item().Background(SurfaceSubtle).Border(0.75f).BorderColor(BorderLight).Padding(7).Text(t =>
            {
                t.DefaultTextStyle(x => x.FontSize(8).FontColor(TextMuted));
                t.Span("Parametry zlecenia: ").SemiBold().FontColor(Black);
                t.Span($"Prąd {quote.ElectricityPricePerKwh:0.00} zł/kWh  •  ");
                t.Span($"Robocizna {quote.LaborRatePerHour:0.00} zł/h  •  ");
                t.Span($"Nieudane wydruki +{quote.FailureRatePercent:0.##}%  •  ");
                t.Span($"Marża {quote.MarginPercent:0.##}%  •  ");
                t.Span($"Rabat zlecenia {quote.DiscountPercent:0.##}%  •  ");
                t.Span($"VAT {quote.VatRate:0}%");
            });

            // Szczegóły każdej pozycji
            col.Item().PaddingTop(2).Text("ROZKŁAD KOSZTÓW WEDŁUG POZYCJI").FontSize(9.5f).Bold().FontColor(Black);

            for (int idx = 0; idx < calc.Items.Count; idx++)
            {
                var ic = calc.Items[idx];
                col.Item().ShowEntire().Border(0.75f).BorderColor(BorderLight).Column(card =>
                {
                    // Czarny pasek nagłówkowy pozycji
                    card.Item().Background(Black).PaddingHorizontal(9).PaddingVertical(6).Row(r =>
                    {
                        r.RelativeItem().Text($"{idx + 1}. {ic.Item.Name}").FontSize(9.5f).Bold().FontColor(White);
                        r.AutoItem().Text($"{ic.Quantity} szt. ({ic.Prints} wydr. × {ic.PiecesPerPrint} szt.)  •  Netto: {Money(ic.NetTotal)}  •  Zysk: {Money(ic.Profit)}")
                            .FontSize(8.2f).SemiBold().FontColor(HeaderSubtle);
                    });

                    card.Item().Padding(9).Column(body =>
                    {
                        body.Spacing(7);

                        // Metadane techniczne
                        body.Item().Text(t =>
                        {
                            t.DefaultTextStyle(x => x.FontSize(8).FontColor(TextMuted));
                            t.Span("Drukarka: ").SemiBold().FontColor(Black);
                            t.Span(string.IsNullOrEmpty(ic.Item.PrinterName) ? "nie przypisano" : ic.Item.PrinterName);
                            t.Span($"  •  Moc: {ic.PowerWatts:0} W");
                            t.Span($"  •  Czas wydruku: {FormatHours(ic.PrintHoursPerPrint)} (łącznie {FormatHours(ic.TotalPrintHours)})");
                            if (ic.Item.UseExternalDrying)
                                t.Span($"  •  Suszenie: {ic.Item.DryingHours:0.#} h ({ic.Item.DryingPowerWatts:0} W)");
                            if (!string.IsNullOrEmpty(ic.Item.SourceFileName))
                                t.Span($"  •  Plik: {ic.Item.SourceFileName}");
                        });

                        // Ostrzeżenia jeśli są
                        if (ic.Warnings.Count > 0)
                        {
                            body.Item().Background(RedBg).Border(0.75f).BorderColor(RedText).Padding(6)
                                .Text("Uwaga: " + string.Join(" ", ic.Warnings)).FontSize(8).SemiBold().FontColor(RedText);
                        }

                        // Dwie kolumny wyraźnie oddzielone pionową linią
                        body.Item().Row(cols =>
                        {
                            // Lewa kolumna: Materiały
                            cols.RelativeItem(1.05f).PaddingRight(12).Column(mc =>
                            {
                                mc.Item().Text("FILAMENTY").FontSize(7.5f).Bold().FontColor(TextMuted);
                                mc.Item().PaddingTop(3).Table(mt =>
                                {
                                    mt.ColumnsDefinition(c =>
                                    {
                                        c.RelativeColumn(3);
                                        c.ConstantColumn(44);
                                        c.ConstantColumn(48);
                                        c.ConstantColumn(56);
                                    });
                                    mt.Header(h =>
                                    {
                                        void H(string s, bool right = false)
                                        {
                                            var c = h.Cell().BorderBottom(0.75f).BorderColor(BorderLight).PaddingBottom(3);
                                            (right ? c.AlignRight().Text(s) : c.Text(s)).FontSize(7.5f).Bold().FontColor(TextMuted);
                                        }
                                        H("Filament"); H("g/wydr.", true); H("Łącznie", true); H("Koszt", true);
                                    });
                                    foreach (var m in ic.Materials)
                                    {
                                        mt.Cell().PaddingVertical(2.5f).Text(m.Name).FontSize(8).FontColor(TextPrimary);
                                        mt.Cell().PaddingVertical(2.5f).AlignRight().Text($"{m.GramsPerPrint:0.#} g").FontSize(8).FontColor(TextMuted);
                                        mt.Cell().PaddingVertical(2.5f).AlignRight().Text($"{m.TotalGrams:0.#} g").FontSize(8).FontColor(TextMuted);
                                        mt.Cell().PaddingVertical(2.5f).AlignRight().Text(Money(m.Cost)).FontSize(8).SemiBold().FontColor(Black);
                                    }
                                });
                            });

                            // Prawa kolumna: Rozkład kosztów z pionową linią podziału
                            cols.RelativeItem(1f).BorderLeft(0.75f).BorderColor(BorderLight).PaddingLeft(12).Table(ct =>
                            {
                                ct.ColumnsDefinition(c => { c.RelativeColumn(); c.ConstantColumn(78); });
                                void Row(string l, decimal v, bool bold = false, string? color = null)
                                {
                                    var c1 = ct.Cell().PaddingVertical(1.8f).Text(l).FontSize(8);
                                    var c2 = ct.Cell().PaddingVertical(1.8f).AlignRight().Text(Money(v)).FontSize(8);
                                    if (bold) { c1.SemiBold(); c2.SemiBold(); }
                                    if (color != null) { c1.FontColor(color); c2.FontColor(color); }
                                }

                                Row($"Materiał ({ic.TotalGrams:0.#} g)", ic.MaterialCost);
                                Row($"Energia ({ic.EnergyKwh:0.00} kWh)", ic.EnergyCost);
                                Row($"Amortyzacja ({ic.Item.PrinterAmortizationPerHour:0.00} zł/h)", ic.AmortizationCost);
                                Row($"Serwis ({ic.Item.PrinterMaintenancePerHour:0.00} zł/h)", ic.MaintenanceCost);
                                Row($"Nieudane wydruki (+{ic.FailureRatePercent:0.##}%)", ic.FailureCost);
                                Row($"Praca ({ic.LaborMinutes:0.#} min)", ic.LaborCost);
                                if (ic.ExtraCost > 0)
                                    Row(string.IsNullOrEmpty(ic.Item.ExtraCostDescription) ? "Dodatki" : $"Dodatki ({ic.Item.ExtraCostDescription})", ic.ExtraCost);

                                ct.Cell().ColumnSpan(2).PaddingVertical(2.5f).LineHorizontal(0.75f).LineColor(BorderLight);
                                Row($"Koszt produkcji ({Money(ic.CostPerPiece)}/szt.)", ic.TotalCost, bold: true, color: Black);

                                ct.Cell().ColumnSpan(2).PaddingVertical(2.5f).LineHorizontal(0.5f).LineColor(BorderLight);
                                Row($"Marża (+{ic.MarginPercent:0.##}%)", ic.MarginAmount, color: TextMuted);
                                if (ic.DiscountAmount > 0)
                                    Row($"Rabat ilościowy (-{ic.DiscountPercent:0.##}%)", -ic.DiscountAmount, color: TextMuted);
                                Row($"Cena netto ({Money(ic.UnitPriceNet)}/szt.)", ic.NetTotal, bold: true, color: Black);
                                Row("Zysk pozycji", ic.Profit, bold: true, color: ic.Profit >= 0 ? GreenText : RedText);
                            });
                        });
                    });
                });
            }

            // Zestawienie łączne: zużycie materiałów + bilans finansowy (identyczna wysokość obu kolumn)
            col.Item().ShowEntire().Row(row =>
            {
                row.Spacing(12);

                // Zużycie materiałów
                row.RelativeItem(1.05f).Border(0.75f).BorderColor(BorderLight).Background(White).Padding(10).Column(c =>
                {
                    c.Item().Text("ŁĄCZNE ZUŻYCIE MATERIAŁÓW").FontSize(8.5f).Bold().FontColor(Black);
                    c.Item().PaddingTop(6).Table(t =>
                    {
                        t.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn();
                            cols.ConstantColumn(58);
                            cols.ConstantColumn(68);
                        });
                        foreach (var m in calc.MaterialSummary)
                        {
                            t.Cell().PaddingVertical(2.5f).Text(m.Name).FontSize(8.2f);
                            t.Cell().PaddingVertical(2.5f).AlignRight().Text($"{m.Grams:0.#} g").FontSize(8.2f).FontColor(TextMuted);
                            t.Cell().PaddingVertical(2.5f).AlignRight().Text(Money(m.Cost)).FontSize(8.2f).SemiBold();
                        }
                        t.Cell().BorderTop(0.75f).BorderColor(BorderLight).PaddingTop(4).Text("Razem").FontSize(8.2f).Bold().FontColor(Black);
                        t.Cell().BorderTop(0.75f).BorderColor(BorderLight).PaddingTop(4).AlignRight().Text($"{calc.TotalGrams:0.#} g").FontSize(8.2f).Bold().FontColor(Black);
                        t.Cell().BorderTop(0.75f).BorderColor(BorderLight).PaddingTop(4).AlignRight().Text(Money(calc.TotalMaterialCost)).FontSize(8.2f).Bold().FontColor(Black);
                    });
                });

                // Bilans całego zlecenia
                row.RelativeItem(1f).Border(0.75f).BorderColor(BorderLight).Background(White).Padding(10).Column(c =>
                {
                    c.Item().Text("BILANS ZLECENIA").FontSize(8.5f).Bold().FontColor(Black);
                    c.Item().PaddingTop(6).Table(t =>
                    {
                        t.ColumnsDefinition(cols => { cols.RelativeColumn(); cols.ConstantColumn(82); });
                        void R(string l, decimal v, bool bold = false, string? color = null)
                        {
                            var a = t.Cell().PaddingVertical(2f).Text(l).FontSize(8.2f);
                            var b = t.Cell().PaddingVertical(2f).AlignRight().Text(Money(v)).FontSize(8.2f);
                            if (bold) { a.SemiBold(); b.SemiBold(); }
                            if (color != null) { a.FontColor(color); b.FontColor(color); }
                        }

                        R("Materiały", calc.TotalMaterialCost);
                        R("Maszyny (prąd + amort. + serwis)", calc.TotalMachineCost);
                        R("Ryzyko (nieudane wydruki)", calc.TotalFailureCost);
                        R("Robocizna", calc.TotalLaborCost);
                        if (calc.TotalExtraCost > 0) R("Koszty dodatkowe", calc.TotalExtraCost);
                        if (calc.PackagingCost > 0) R("Pakowanie", calc.PackagingCost);
                        if (calc.ShippingCost > 0) R("Wysyłka", calc.ShippingCost);
                        t.Cell().ColumnSpan(2).PaddingVertical(3).LineHorizontal(0.75f).LineColor(BorderLight);
                        R("Koszt całkowity", calc.TotalCost, bold: true, color: Black);
                        if (calc.DiscountAmount > 0)
                            R(calc.DiscountPercent > 0 ? $"Rabat zlecenia (-{calc.DiscountPercent:0.##}%)" : "Rabat zlecenia", -calc.DiscountAmount, color: TextMuted);
                        if (calc.MinimumOrderSurcharge > 0) R("Dopłata do minimum", calc.MinimumOrderSurcharge, color: TextMuted);
                        R("Przychód netto", calc.TotalNet, bold: true, color: Black);
                        if (calc.VatRate > 0m)
                        {
                            R($"VAT ({calc.VatRate:0}%)", calc.VatAmount, color: TextMuted);
                            R("Brutto dla klienta", calc.TotalGross, bold: true, color: Black);
                        }
                        R($"Zysk netto ({calc.ProfitPercentOfNet:0.0}%)", calc.Profit, bold: true, color: calc.Profit >= 0 ? GreenText : RedText);
                    });
                });
            });

            if (!string.IsNullOrWhiteSpace(quote.InternalNotes))
            {
                col.Item().ShowEntire().Background(SurfaceLight).Border(0.75f).BorderColor(BorderLight).Padding(9).Column(c =>
                {
                    c.Item().Text("UWAGI WEWNĘTRZNE").FontSize(8).Bold().FontColor(Black);
                    c.Item().PaddingTop(3).Text(quote.InternalNotes).FontSize(8.5f).FontColor(TextPrimary);
                });
            }
        });
    }

    // =========================================================================
    // Pomocnicze
    // =========================================================================

    private static void ComposeFooter(IContainer container, string leftText)
    {
        container.Column(col =>
        {
            col.Item().LineHorizontal(0.75f).LineColor(BorderLight);
            col.Item().PaddingTop(5).Row(row =>
            {
                row.RelativeItem().Text(leftText).FontSize(8).FontColor(TextMuted);
                row.AutoItem().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(8).FontColor(TextMuted));
                    t.Span("Strona ");
                    t.CurrentPageNumber();
                    t.Span(" z ");
                    t.TotalPages();
                });
            });
        });
    }

    private static string Money(decimal value) => string.Format(Pl, "{0:N2} zł", value);

    private static string FormatHours(decimal hours)
    {
        var totalMin = (int)Math.Round(hours * 60m);
        return totalMin < 60 ? $"{totalMin} min" : $"{totalMin / 60} h {totalMin % 60:00} min";
    }

    private static string FormatAddress(string street, string postal, string city)
    {
        var cityLine = string.Join(' ', new[] { postal, city }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return string.Join(", ", new[] { street, cityLine }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private static void EnsureDir(string outputPath)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    }
}
