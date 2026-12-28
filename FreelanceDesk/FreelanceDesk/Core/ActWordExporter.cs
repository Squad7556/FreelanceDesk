using System.IO.Compression;
using System.Security;
using System.Text;
using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Формує документ Word (DOCX) «Акт виконаних робіт» за даними проєкту.</summary>
public static class ActWordExporter
{
    private const string WordNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static void Export(FreelanceService service, Guid projectId, string path)
    {
        var project = service.GetProject(projectId);
        var client = service.GetClient(project.ClientId);
        var finance = service.ProjectFinance(projectId);
        var tasks = service.TaskRows(projectId).Where(t => t.Status == WorkStatus.Done.Name()).ToList();

        var body = new StringBuilder();
        body.Append(Paragraph("АКТ ВИКОНАНИХ РОБІТ", bold: true, center: true, size: 32));
        body.Append(Paragraph($"від {service.Today:dd.MM.yyyy}", center: true));
        body.Append(Paragraph($"Проєкт: {project.Title}"));
        body.Append(Paragraph($"Замовник: {client.DisplayName()}, тел. {client.Phone}"));
        body.Append(Paragraph($"Строк виконання: {project.StartDate:dd.MM.yyyy} – {project.Deadline:dd.MM.yyyy}"));
        body.Append(Paragraph($"Стан проєкту: {project.Status.Name()}"));
        body.Append(Paragraph("Перелік виконаних завдань:", bold: true));

        var rows = new List<string[]> { new[] { "№", "Завдання", "Виконавець", "Години" } };
        rows.AddRange(tasks.Select((t, i) => new[] { (i + 1).ToString(), t.Title, t.Freelancer, t.Logged.ToString("0.##") }));
        body.Append(Table(rows));

        body.Append(Paragraph($"Вартість робіт за договором: {finance.Budget:N2} грн", bold: true, before: 240));
        body.Append(Paragraph($"Сплачено замовником: {finance.Received:N2} грн"));
        body.Append(Paragraph($"До сплати: {finance.ClientDebt:N2} грн"));
        body.Append(Paragraph("Сторони претензій щодо обсягу та якості робіт не мають."));
        body.Append(Paragraph("Виконавець ______________            Замовник ______________", before: 360));

        var document =
            $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<w:document xmlns:w=\"{WordNs}\"><w:body>{body}" +
            "<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/>" +
            "<w:pgMar w:top=\"1134\" w:right=\"850\" w:bottom=\"1134\" w:left=\"1701\" w:header=\"709\" w:footer=\"709\" w:gutter=\"0\"/>" +
            "</w:sectPr></w:body></w:document>";

        if (File.Exists(path)) File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        AddEntry(zip, "[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "</Types>");
        AddEntry(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
            "</Relationships>");
        AddEntry(zip, "word/document.xml", document);
    }

    private static void AddEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Run(string text, bool bold, int size) =>
        "<w:r><w:rPr><w:rFonts w:ascii=\"Times New Roman\" w:hAnsi=\"Times New Roman\" w:cs=\"Times New Roman\"/>" +
        (bold ? "<w:b/>" : "") + $"<w:sz w:val=\"{size}\"/></w:rPr>" +
        $"<w:t xml:space=\"preserve\">{SecurityElement.Escape(text)}</w:t></w:r>";

    private static string Paragraph(string text, bool bold = false, bool center = false, int size = 28, int before = 0) =>
        $"<w:p><w:pPr><w:spacing w:before=\"{before}\" w:after=\"120\"/>" + (center ? "<w:jc w:val=\"center\"/>" : "") + "</w:pPr>" +
        Run(text, bold, size) + "</w:p>";

    private static string Table(List<string[]> rows)
    {
        var widths = new[] { 600, 4600, 2800, 1300 };
        var sb = new StringBuilder("<w:tbl><w:tblPr><w:tblW w:w=\"9300\" w:type=\"dxa\"/><w:tblBorders>");
        foreach (var side in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
            sb.Append($"<w:{side} w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"000000\"/>");
        sb.Append("</w:tblBorders></w:tblPr><w:tblGrid>");
        foreach (var w in widths) sb.Append($"<w:gridCol w:w=\"{w}\"/>");
        sb.Append("</w:tblGrid>");
        for (var r = 0; r < rows.Count; r++)
        {
            sb.Append("<w:tr>");
            for (var c = 0; c < widths.Length; c++)
                sb.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{widths[c]}\" w:type=\"dxa\"/></w:tcPr>")
                  .Append("<w:p>").Append(Run(rows[r][c], r == 0, 24)).Append("</w:p></w:tc>");
            sb.Append("</w:tr>");
        }
        return sb.Append("</w:tbl>").ToString();
    }
}
