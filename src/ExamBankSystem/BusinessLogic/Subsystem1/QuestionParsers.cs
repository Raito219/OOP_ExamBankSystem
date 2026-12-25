using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ExamBankSystem.Domain;

namespace ExamBankSystem.BusinessLogic.Subsystem1;

public interface IQuestionFileParser
{
    FileFormat SupportedFormat { get; }
    List<Question> Parse(string filePath, QuestionType type, string bankId);
}

internal static class ParserFileHelper
{
    public static string ReadStrictUtf8(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Không tìm thấy tệp '{filePath}'.", filePath);

        byte[] bytes = File.ReadAllBytes(filePath);
        if (bytes.Length == 0)
            throw new FormatException("Tệp đầu vào rỗng.");

        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        int offset = (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) ? 3 : 0;
        string content = strictUtf8.GetString(bytes, offset, bytes.Length - offset);
        if (string.IsNullOrWhiteSpace(content))
            throw new FormatException("Tệp đầu vào không có nội dung.");

        return content;
    }
}

// D14: Định dạng TXT (nhãn chữ cái mở rộng A, B, C, D, E...; tiền tố * cho đáp án đúng; EXPLAIN tùy chọn)
public sealed partial class TxtQuestionParser : IQuestionFileParser
{
    private readonly IQuestionFactory _factory;
    public FileFormat SupportedFormat => FileFormat.Txt;

    public TxtQuestionParser(IQuestionFactory factory) => _factory = factory ?? throw new ArgumentNullException(nameof(factory));

    [GeneratedRegex(@"^(\*)?([A-Z]+):(.*)$")]
    private static partial Regex OptionLineRegex();

    public List<Question> Parse(string filePath, QuestionType type, string bankId)
    {
        string raw = ParserFileHelper.ReadStrictUtf8(filePath).Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = raw.Split('\n');

        var blocks = new List<List<string>>();
        var current = new List<string>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                if (current.Count > 0)
                {
                    blocks.Add(current);
                    current = new List<string>();
                }
            }
            else
            {
                current.Add(line.Trim());
            }
        }
        if (current.Count > 0) blocks.Add(current);
        if (blocks.Count == 0) throw new FormatException("Không tìm thấy câu hỏi nào trong tệp TXT.");

        var result = new List<Question>();
        for (int b = 0; b < blocks.Count; b++)
        {
            var block = blocks[b];
            if (!block[0].StartsWith("Q:", StringComparison.Ordinal))
                throw new FormatException($"Câu #{b + 1}: Thiếu tiền tố 'Q:' ở dòng đầu.");

            string qContent = block[0][2..].Trim();
            var options = new List<AnswerOption>();
            var seenLabels = new HashSet<string>(StringComparer.Ordinal);
            string? explanation = null;
            bool explanationSeen = false;

            for (int i = 1; i < block.Count; i++)
            {
                string line = block[i];
                if (line.StartsWith("EXPLAIN:", StringComparison.Ordinal))
                {
                    if (explanationSeen)
                        throw new FormatException($"Câu #{b + 1}: Xuất hiện nhiều dòng EXPLAIN.");
                    explanationSeen = true;
                    explanation = line["EXPLAIN:".Length..].Trim();
                    continue;
                }

                if (explanationSeen)
                    throw new FormatException($"Câu #{b + 1}: Không được có dòng phương án sau EXPLAIN.");

                var match = OptionLineRegex().Match(line);
                if (!match.Success)
                    throw new FormatException($"Câu #{b + 1}: Sai cấu trúc dòng '{line}'.");

                bool isCorrect = match.Groups[1].Success;
                string label = match.Groups[2].Value;
                string optContent = match.Groups[3].Value.Trim();

                if (!seenLabels.Add(label))
                    throw new FormatException($"Câu #{b + 1}: Trùng nhãn phương án '{label}'.");

                options.Add(new AnswerOption(label, optContent, isCorrect));
            }

            result.Add(_factory.Create(type, bankId, qContent, options, explanation));
        }

        return result;
    }
}

// D15: Định dạng CSV (Header: Content,Options,CorrectOptionIds,Explanation; escape \|; CorrectOptionIds tách bởi ;)
public sealed class CsvQuestionParser : IQuestionFileParser
{
    private readonly IQuestionFactory _factory;
    public FileFormat SupportedFormat => FileFormat.Csv;

    public CsvQuestionParser(IQuestionFactory factory) => _factory = factory ?? throw new ArgumentNullException(nameof(factory));

    public List<Question> Parse(string filePath, QuestionType type, string bankId)
    {
        string raw = ParserFileHelper.ReadStrictUtf8(filePath);
        var rows = ParseCsvRecords(raw);

        while (rows.Count > 0 && rows[^1].Count == 1 && string.IsNullOrWhiteSpace(rows[^1][0]))
            rows.RemoveAt(rows.Count - 1);

        if (rows.Count < 2)
            throw new FormatException("Tệp CSV phải có dòng header và ít nhất 1 dòng câu hỏi.");

        var header = rows[0];
        if (header.Count != 4 ||
            header[0].Trim() != "Content" ||
            header[1].Trim() != "Options" ||
            header[2].Trim() != "CorrectOptionIds" ||
            header[3].Trim() != "Explanation")
        {
            throw new FormatException("Header CSV không hợp lệ. Yêu cầu đúng: Content,Options,CorrectOptionIds,Explanation");
        }

        var result = new List<Question>();
        for (int r = 1; r < rows.Count; r++)
        {
            var cols = rows[r];
            if (cols.Count != 4)
                throw new FormatException($"Dòng CSV #{r + 1}: Số cột phải bằng 4 (thực tế: {cols.Count}).");

            string content = cols[0].Trim();
            string optionsCol = cols[1].Trim();
            string correctCol = cols[2].Trim();
            string? explanation = string.IsNullOrWhiteSpace(cols[3]) ? null : cols[3].Trim();

            if (string.IsNullOrWhiteSpace(correctCol))
                throw new FormatException($"Dòng CSV #{r + 1}: Thiếu CorrectOptionIds.");

            var correctIds = correctCol.Split(';');
            var correctSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cid in correctIds)
            {
                string trimmed = cid.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                    throw new FormatException($"Dòng CSV #{r + 1}: CorrectOptionIds chứa mục rỗng.");
                if (!correctSet.Add(trimmed))
                    throw new FormatException($"Dòng CSV #{r + 1}: Trùng đáp án đúng '{trimmed}'.");
            }

            var optionTokens = SplitEscapedPipe(optionsCol);
            var options = new List<AnswerOption>();
            var optionIdSet = new HashSet<string>(StringComparer.Ordinal);

            foreach (var token in optionTokens)
            {
                int colonIdx = token.IndexOf(':');
                if (colonIdx <= 0)
                    throw new FormatException($"Dòng CSV #{r + 1}: Sai định dạng phương án '{token}'.");

                string optId = token[..colonIdx].Trim();
                string optText = token[(colonIdx + 1)..].Trim();

                if (!optionIdSet.Add(optId))
                    throw new FormatException($"Dòng CSV #{r + 1}: Trùng nhãn phương án '{optId}'.");

                options.Add(new AnswerOption(optId, optText, correctSet.Contains(optId)));
            }

            if (correctSet.Any(cid => !optionIdSet.Contains(cid)))
                throw new FormatException($"Dòng CSV #{r + 1}: CorrectOptionIds chứa nhãn không tồn tại trong Options.");

            result.Add(_factory.Create(type, bankId, content, options, explanation));
        }

        return result;
    }

    private static List<string> SplitEscapedPipe(string input)
    {
        var tokens = new List<string>();
        var sb = new StringBuilder();
        for (int i = 0; i < input.Length; i++)
        {
            if (input[i] == '\\' && i + 1 < input.Length && input[i + 1] == '|')
            {
                sb.Append('|');
                i++;
            }
            else if (input[i] == '|')
            {
                tokens.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(input[i]);
            }
        }
        tokens.Add(sb.ToString());
        return tokens;
    }

    private static List<List<string>> ParseCsvRecords(string text)
    {
        var records = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        bool closedQuote = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                        closedQuote = true;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (closedQuote && c != ',' && c != '\r' && c != '\n')
                    throw new FormatException("Lỗi cú pháp CSV: Ký tự sau dấu ngoặc kép đóng.");
                if (c == '"' && field.Length == 0)
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    closedQuote = false;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    row.Add(field.ToString());
                    field.Clear();
                    records.Add(row);
                    row = new List<string>();
                    closedQuote = false;
                }
                else
                {
                    if (c == '"') throw new FormatException("Lỗi cú pháp CSV: Dấu ngoặc kép không hợp lệ.");
                    field.Append(c);
                }
            }
        }

        if (inQuotes)
            throw new FormatException("Lỗi cú pháp CSV: Dấu ngoặc kép chưa được đóng.");

        if (field.Length > 0 || row.Count > 0 || closedQuote)
        {
            row.Add(field.ToString());
            records.Add(row);
        }

        return records;
    }
}

// D16: Định dạng JSON (kiểm tra chặt kiểu dữ liệu, trường bắt buộc, OptionId duy nhất)
public sealed class JsonQuestionParser : IQuestionFileParser
{
    private readonly IQuestionFactory _factory;
    public FileFormat SupportedFormat => FileFormat.Json;

    public JsonQuestionParser(IQuestionFactory factory) => _factory = factory ?? throw new ArgumentNullException(nameof(factory));

    public List<Question> Parse(string filePath, QuestionType type, string bankId)
    {
        string raw = ParserFileHelper.ReadStrictUtf8(filePath);
        using var doc = JsonDocument.Parse(raw);

        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new FormatException("Tệp JSON phải là một mảng các đối tượng câu hỏi.");

        var result = new List<Question>();
        int idx = 0;
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            idx++;
            if (item.ValueKind != JsonValueKind.Object)
                throw new FormatException($"Phần tử JSON #{idx} không phải đối tượng.");

            if (!item.TryGetProperty("content", out var contentEl) || contentEl.ValueKind != JsonValueKind.String)
                throw new FormatException($"Phần tử JSON #{idx}: Trường 'content' phải là chuỗi bắt buộc.");
            string content = contentEl.GetString()!;

            string? explanation = null;
            if (item.TryGetProperty("explanation", out var explainEl))
            {
                if (explainEl.ValueKind == JsonValueKind.String)
                    explanation = explainEl.GetString();
                else if (explainEl.ValueKind != JsonValueKind.Null)
                    throw new FormatException($"Phần tử JSON #{idx}: Trường 'explanation' phải là chuỗi hoặc null.");
            }

            if (!item.TryGetProperty("options", out var optionsEl) || optionsEl.ValueKind != JsonValueKind.Array || optionsEl.GetArrayLength() == 0)
                throw new FormatException($"Phần tử JSON #{idx}: Trường 'options' phải là mảng không rỗng.");

            var options = new List<AnswerOption>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var optEl in optionsEl.EnumerateArray())
            {
                if (optEl.ValueKind != JsonValueKind.Object)
                    throw new FormatException($"Phần tử JSON #{idx}: Một phương án không phải đối tượng.");

                if (!optEl.TryGetProperty("optionId", out var idEl) || idEl.ValueKind != JsonValueKind.String)
                    throw new FormatException($"Phần tử JSON #{idx}: Thiếu hoặc sai kiểu 'optionId'.");
                if (!optEl.TryGetProperty("content", out var optContentEl) || optContentEl.ValueKind != JsonValueKind.String)
                    throw new FormatException($"Phần tử JSON #{idx}: Thiếu hoặc sai kiểu 'content' của phương án.");
                if (!optEl.TryGetProperty("isCorrect", out var correctEl) ||
                    (correctEl.ValueKind != JsonValueKind.True && correctEl.ValueKind != JsonValueKind.False))
                    throw new FormatException($"Phần tử JSON #{idx}: Thiếu hoặc sai kiểu boolean 'isCorrect'.");

                string optId = idEl.GetString()!.Trim();
                if (!seenIds.Add(optId))
                    throw new FormatException($"Phần tử JSON #{idx}: Trùng optionId '{optId}'.");

                options.Add(new AnswerOption(optId, optContentEl.GetString()!, correctEl.GetBoolean()));
            }

            result.Add(_factory.Create(type, bankId, content, options, explanation));
        }

        if (result.Count == 0)
            throw new FormatException("Mảng JSON không chứa câu hỏi nào.");

        return result;
    }
}
