using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace RandomRanker;

public sealed class RankItem
{
    public int Rank { get; set; }
    public string Text { get; set; } = string.Empty;
}

/// <summary>导出排名结果：Word (.docx)、Markdown (.md)、CSV (.csv)。</summary>
public static class Exporter
{
    private const string TitleDefault = "随机排名结果";

    // ───────────────────────── Word (.docx) ─────────────────────────

    public static string ExportDocx(IReadOnlyList<RankItem> items, string path, string title = TitleDefault, int groupSize = 1)
    {
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        // 单个文本 run
        XElement Run(string text, bool bold = false, string? halfPoints = null, string? color = null)
        {
            var rPr = new XElement(w + "rPr");
            if (bold) rPr.Add(new XElement(w + "b"));
            if (color != null) rPr.Add(new XElement(w + "color", new XAttribute(w + "val", color)));
            if (halfPoints != null)
            {
                rPr.Add(new XElement(w + "sz", new XAttribute(w + "val", halfPoints)));
                rPr.Add(new XElement(w + "szCs", new XAttribute(w + "val", halfPoints)));
            }
            return new XElement(w + "r",
                rPr.HasElements ? rPr : null,
                new XElement(w + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text ?? string.Empty));
        }

        // 段落
        XElement Para(string? align = null, string? after = null, params XElement[] runs)
        {
            var pPr = new XElement(w + "pPr");
            if (after != null) pPr.Add(new XElement(w + "spacing", new XAttribute(w + "after", after)));
            if (align != null) pPr.Add(new XElement(w + "jc", new XAttribute(w + "val", align)));
            return new XElement(w + "p", pPr.HasElements ? pPr : null, runs);
        }

        // 表格边框定义
        XElement Border(string name) => new(w + name,
            new XAttribute(w + "val", "single"),
            new XAttribute(w + "sz", "6"),
            new XAttribute(w + "space", "0"),
            new XAttribute(w + "color", "D0D7DE"));

        // 单元格
        XElement Cell(string text, bool bold, string align, int widthTwips, string? fill = null, string? color = null)
        {
            var tcPr = new XElement(w + "tcPr",
                new XElement(w + "tcW", new XAttribute(w + "w", widthTwips), new XAttribute(w + "type", "dxa")));
            if (fill != null)
                tcPr.Add(new XElement(w + "shd",
                    new XAttribute(w + "val", "clear"),
                    new XAttribute(w + "color", "auto"),
                    new XAttribute(w + "fill", fill)));
            var pPr = new XElement(w + "pPr",
                new XElement(w + "spacing", new XAttribute(w + "before", "60"), new XAttribute(w + "after", "60")),
                new XElement(w + "jc", new XAttribute(w + "val", align)));
            return new XElement(w + "tc", tcPr,
                new XElement(w + "p", pPr, Run(text, bold, "21", color)));
        }

        // 表格：名次 | （组别）| 条目
        var gs = Math.Max(1, groupSize);
        var grouped = gs > 1;
        const int rankW = 1700, groupW = 1600, itemWGrouped = 5726, itemWFull = 7226, rankWFull = 1800;
        var rankWidth = grouped ? rankW : rankWFull;
        var itemWidth = grouped ? itemWGrouped : itemWFull;

        var headerCells = new List<XElement>
        {
            Cell("名次", true, "center", rankWidth, "EEF2FF", "3730A3")
        };
        if (grouped) headerCells.Add(Cell("组别", true, "center", groupW, "EEF2FF", "3730A3"));
        headerCells.Add(Cell("条目", true, "left", itemWidth, "EEF2FF", "3730A3"));

        var rows = new List<XElement>
        {
            new(w + "tr", new XElement(w + "trPr", new XElement(w + "tblHeader")), headerCells)
        };
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var cells = new List<XElement>
            {
                Cell(it.Rank.ToString(), true, "center", rankWidth, null, "4F46E5")
            };
            if (grouped) cells.Add(Cell($"第 {i / gs + 1} 组", true, "center", groupW, null, "4F46E5"));
            cells.Add(Cell(it.Text, false, "left", itemWidth));
            rows.Add(new XElement(w + "tr", cells));
        }

        var gridCols = new List<XElement>
        {
            new(w + "gridCol", new XAttribute(w + "w", rankWidth))
        };
        if (grouped) gridCols.Add(new XElement(w + "gridCol", new XAttribute(w + "w", groupW)));
        gridCols.Add(new XElement(w + "gridCol", new XAttribute(w + "w", itemWidth)));

        var table = new XElement(w + "tbl",
            new XElement(w + "tblPr",
                new XElement(w + "tblW", new XAttribute(w + "w", "0"), new XAttribute(w + "type", "auto")),
                new XElement(w + "tblBorders",
                    Border("top"), Border("left"), Border("bottom"), Border("right"),
                    Border("insideH"), Border("insideV")),
                new XElement(w + "tblLook",
                    new XAttribute(w + "val", "04A0"), new XAttribute(w + "firstRow", "1"),
                    new XAttribute(w + "lastRow", "0"), new XAttribute(w + "firstColumn", "1"),
                    new XAttribute(w + "lastColumn", "0"), new XAttribute(w + "noHBand", "0"),
                    new XAttribute(w + "noVBand", "1"))),
            new XElement(w + "tblGrid", gridCols),
            rows);

        var summary = $"生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}    参与数量：{items.Count} 条";
        if (grouped) summary += $"    分组：每组 {gs} 项（共 {GroupCount(items.Count, gs)} 组）";
        summary += "    排名方式：随机打乱（Fisher–Yates）";

        var body = new XElement(w + "body",
            Para("center", "80", Run(title, true, "40")),
            Para("center", "240", Run(summary, color: "6B7280", halfPoints: "19")),
            table,
            Para("center", "0", Run(
                "本结果由「随机排名器」使用密码学安全随机源打乱生成，仅作抽奖、分组等用途参考。",
                color: "8B949E", halfPoints: "18")),
            new XElement(w + "sectPr",
                new XElement(w + "pgSz", new XAttribute(w + "w", "11906"), new XAttribute(w + "h", "16838")),
                new XElement(w + "pgMar",
                    new XAttribute(w + "top", "1440"), new XAttribute(w + "right", "1440"),
                    new XAttribute(w + "bottom", "1440"), new XAttribute(w + "left", "1440"),
                    new XAttribute(w + "header", "720"), new XAttribute(w + "footer", "720"),
                    new XAttribute(w + "gutter", "0"))));

        var doc = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(w + "document", body));

        // ── 包内其它部件 ──
        XNamespace ct = "http://schemas.openxmlformats.org/package/2006/content-types";
        var contentTypes = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(ct + "Types",
                new XElement(ct + "Default", new XAttribute("Extension", "rels"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ct + "Default", new XAttribute("Extension", "xml"),
                    new XAttribute("ContentType", "application/xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/word/document.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/word/styles.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"))));

        XNamespace rel = "http://schemas.openxmlformats.org/package/2006/relationships";
        var rootRels = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(rel + "Relationships",
                new XElement(rel + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "word/document.xml"))));

        var docRels = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(rel + "Relationships",
                new XElement(rel + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
                    new XAttribute("Target", "styles.xml"))));

        var styles = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(w + "styles",
                new XElement(w + "docDefaults",
                    new XElement(w + "rPrDefault",
                        new XElement(w + "rPr",
                            new XElement(w + "rFonts",
                                new XAttribute(w + "ascii", "Microsoft YaHei"),
                                new XAttribute(w + "hAnsi", "Microsoft YaHei"),
                                new XAttribute(w + "eastAsia", "Microsoft YaHei"),
                                new XAttribute(w + "cs", "Microsoft YaHei")),
                            new XElement(w + "sz", new XAttribute(w + "val", "21")),
                            new XElement(w + "szCs", new XAttribute(w + "val", "21")))),
                    new XElement(w + "pPrDefault",
                        new XElement(w + "pPr",
                            new XElement(w + "spacing",
                                new XAttribute(w + "after", "80"),
                                new XAttribute(w + "line", "300"),
                                new XAttribute(w + "lineRule", "auto"))))),
                new XElement(w + "style",
                    new XAttribute(w + "type", "paragraph"),
                    new XAttribute(w + "default", "1"),
                    new XAttribute(w + "styleId", "Normal"),
                    new XElement(w + "name", new XAttribute(w + "val", "Normal")),
                    new XElement(w + "qFormat"))));

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        void Add(string entryName, XDocument xml)
        {
            var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using var s = entry.Open();
            var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false };
            using var xw = XmlWriter.Create(s, settings);
            xml.Save(xw);
        }

        Add("[Content_Types].xml", contentTypes);
        Add("_rels/.rels", rootRels);
        Add("word/document.xml", doc);
        Add("word/styles.xml", styles);
        Add("word/_rels/document.xml.rels", docRels);

        return path;
    }

    // ───────────────────────── Markdown ─────────────────────────

    public static string ExportMarkdown(IReadOnlyList<RankItem> items, string path, string title = TitleDefault, int groupSize = 1)
    {
        var gs = Math.Max(1, groupSize);
        var grouped = gs > 1;
        var sb = new StringBuilder();
        sb.AppendLine($"# {title}");
        sb.AppendLine();
        sb.AppendLine($"- 生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"- 参与数量：{items.Count} 条");
        if (grouped) sb.AppendLine($"- 分组：每组 {gs} 项（共 {GroupCount(items.Count, gs)} 组）");
        sb.AppendLine("- 排名方式：随机打乱（Fisher–Yates）");
        sb.AppendLine();
        if (grouped)
        {
            sb.AppendLine("| 名次 | 组别 | 条目 |");
            sb.AppendLine("| :---: | :---: | --- |");
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i];
                sb.AppendLine($"| {it.Rank} | 第 {i / gs + 1} 组 | {EscapeMd(it.Text)} |");
            }
        }
        else
        {
            sb.AppendLine("| 名次 | 条目 |");
            sb.AppendLine("| :---: | --- |");
            foreach (var it in items)
                sb.AppendLine($"| {it.Rank} | {EscapeMd(it.Text)} |");
        }
        sb.AppendLine();
        sb.AppendLine("> 本结果由「随机排名器」使用密码学安全随机源打乱生成。");

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        return path;
    }

    private static int GroupCount(int count, int groupSize) => (count + groupSize - 1) / groupSize;

    private static string EscapeMd(string s)
        => (s ?? string.Empty).Replace("|", "\\|").Replace("\r\n", "<br>").Replace("\n", "<br>").Replace("\r", "<br>");

    // ───────────────────────── CSV ─────────────────────────

    public static string ExportCsv(IReadOnlyList<RankItem> items, string path, int groupSize = 1)
    {
        var gs = Math.Max(1, groupSize);
        var grouped = gs > 1;
        var sb = new StringBuilder();
        sb.AppendLine(grouped ? "名次,组别,条目" : "名次,条目");
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (grouped)
                sb.AppendLine($"{it.Rank},\"第 {i / gs + 1} 组\",\"{CsvQuote(it.Text)}\"");
            else
                sb.AppendLine($"{it.Rank},\"{CsvQuote(it.Text)}\"");
        }

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true)); // 带 BOM，Excel 打开中文不乱码
        return path;
    }

    private static string CsvQuote(string s) => (s ?? string.Empty).Replace("\"", "\"\"");
}