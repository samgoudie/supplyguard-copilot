using System.Globalization;
using System.Text.RegularExpressions;

namespace SupplyGuard.Core;

public sealed record ChatTurn(string? Role, string? Content);
public sealed record ChatRequest(IReadOnlyList<ChatTurn?>? Messages, string? MedicineId);
public sealed record ChatPrompt(string Label, string Question, bool RequiresMedicine);
public sealed record ChatSource(string Id, string Label, string Detail, DateTimeOffset AsOf);
public sealed record ChatAnswer(string Mode, bool Supported, string Answer, string? MedicineId,
    DateTimeOffset DataAsOf, IReadOnlyList<ChatSource> Sources);

public static class SupplyChat
{
    public const int MaxMessages = 11;
    public const int MaxMessageLength = 2000;
    public const string ReplayNotice =
        "Local Replay: bounded, rule-based queries over synthetic dashboard data. No Fabric or model inference. " +
        "These are generated synthetic snapshots, not live supply-chain observations.";

    public static readonly IReadOnlyList<ChatPrompt> Prompts =
    [
        new("Spot shortage risks", "Which medicines could run short within eight weeks?", false),
        new("Explain the forecast", "Why is this medicine's projected stock falling?", true),
        new("Check stock cover", "How long will current stock last if no deliveries arrive?", true),
        new("Check the next delivery", "When is the next planned delivery, and how many units are expected?", true),
        new("Understand demand", "How has demand for this medicine changed over the historical period?", true),
        new("Challenge the assumptions", "Which assumptions or missing data make this forecast uncertain?", true)
    ];

    public static string? Validate(ChatRequest request) => Validate(request, null);

    public static string? Validate(ChatRequest request, IReadOnlyCollection<string>? knownMedicineIds)
    {
        if (request.Messages is not { Count: > 0 and <= MaxMessages })
            return $"Provide between 1 and {MaxMessages} conversation messages.";
        if (request.Messages.Count % 2 == 0)
            return "The conversation must end with a user question.";
        for (var i = 0; i < request.Messages.Count; i++)
        {
            var turn = request.Messages[i];
            if (turn?.Role != (i % 2 == 0 ? "user" : "assistant"))
                return "Messages must alternate user and assistant roles, starting with a user.";
            if (string.IsNullOrWhiteSpace(turn.Content) || turn.Content.Length > MaxMessageLength)
                return $"Each message must contain between 1 and {MaxMessageLength} characters.";
        }
        if (knownMedicineIds is null ? !MedicineCatalog.IsValid(request.MedicineId) :
            request.MedicineId is not null && !knownMedicineIds.Contains(request.MedicineId, StringComparer.Ordinal))
            return "Choose a medicine from the synthetic catalogue.";
        return null;
    }

    public static ChatAnswer Reply(ChatRequest request) => Reply(request, MedicineCatalog.Snapshot());

    public static ChatAnswer Reply(ChatRequest request, IReadOnlyList<MedicineAvailabilityInfo> data)
    {
        if (data.Count == 0) throw new InvalidDataException("A verified medicine snapshot is required for local chat.");
        if (Validate(request, data.Select(m => m.Id).ToArray()) is { } error) throw new ArgumentException(error, nameof(request));
        var questions = request.Messages!.Where(turn => turn!.Role == "user")
            .Select(turn => turn!.Content!).ToArray();
        var latest = questions[^1];
        var mentioned = FindMedicines(latest, data);
        if (mentioned.Length > 1)
            return Unsupported("Local Replay cannot compare named medicines in one question. Ask about one medicine, " +
                "or use the portfolio shortage prompt.", null);
        var medicineId = mentioned.SingleOrDefault()?.Id ??
            questions.Reverse().Select(text => FindMedicines(text, data)).FirstOrDefault(matches => matches.Length == 1)?[0].Id ??
            request.MedicineId;
        var question = Normalise(latest, data);
        var intent = Intent(question);
        if (Matches(question, @"^(and |what about |how about )?(this medicine|in \d+ weeks|\d+ weeks)$"))
            intent = questions.SkipLast(1).Reverse().Select(text => Intent(Normalise(text, data)))
                .FirstOrDefault(value => value is not null);
        if (intent is null)
            return Unsupported("Local Replay only recognises the starter-question topics and simple follow-ups. " +
                "I cannot interpret that question reliably. Use a suggested prompt or ask about stock cover, " +
                "the next delivery, demand history, forecast drivers or assumptions. " +
                "Location filters, supplier comparisons, what-if scenarios and real-world actions are not supported.", medicineId);

        if (intent == "portfolio")
        {
            var horizonMatch = Regex.Match(question, @"\b(\d+)\s+weeks\b");
            var horizon = horizonMatch.Success && int.TryParse(horizonMatch.Groups[1].Value, out var weeks) ? weeks : 8;
            if (horizon is < 1 or > SupplyForecasting.ForecastWeeks)
                return Unsupported("The synthetic forecast covers 1 to 26 weeks only.", null);
            var risks = data.Select(item => (Item: item, Shortage: item.Outlook.Forecast
                    .FirstOrDefault(week => week.Week <= horizon && week.NetStock <= 0)))
                .Where(item => item.Shortage is not null).OrderBy(item => item.Shortage!.Week).ToArray();
            var answer = risks.Length == 0 ? $"No medicine has a projected weekly shortfall within {horizon} weeks in this synthetic scenario."
                : $"Projected weekly shortfalls within {horizon} weeks:\n" + string.Join("\n",
                    risks.Select(item => $"{item.Item.Product.Name} ({item.Item.Id}): week {item.Shortage!.Week}, " +
                        $"ending {Date(item.Shortage.WeekEnding)}; net balance {Number(item.Shortage.NetStock)} units."));
            answer += "\n\nNegative net balance represents cumulative unmet units, not negative physical stock. " +
                "This is a forecast under scripted delivery assumptions, not a confirmed shortage or clinical priority.";
            return new("replay", true, answer, null, data[0].Stock.ObservedAt,
                data.Select(item => Source(item, "forecast")).ToArray());
        }

        if (medicineId is null)
            return Unsupported("Select a medicine or include its name in your question.", null);
        var medicine = data.Single(item => item.Id == medicineId);
        var prefix = $"{medicine.Product.Name} ({medicine.Id}) - synthetic inventory units:\n";
        string text;
        string[] sourceKinds;
        switch (intent)
        {
            case "cover":
                text = $"{Number(medicine.Stock.OnHand)} units in stock / {Number(medicine.Stock.DailyDemand)} units used each day = " +
                    $"{Number(medicine.Stock.OnHand / medicine.Stock.DailyDemand)} days of supply without deliveries. " +
                    "This snapshot calculation is different from the longer-range forecast, which includes planned receipts and changing demand.";
                sourceKinds = ["stock"];
                break;
            case "delivery":
                var delivery = medicine.Outlook.Forecast.FirstOrDefault(week => week.PlannedReceipts > 0);
                text = delivery is null ? "No delivery is planned in the 26-week synthetic forecast."
                    : $"The next planned delivery is {Number(delivery.PlannedReceipts)} units in week {delivery.Week}, " +
                      $"ending {Date(delivery.WeekEnding)}. This is a weekly scenario assumption, " +
                      "not a confirmed order, exact arrival date or supplier commitment.";
                sourceKinds = ["forecast"];
                break;
            case "demand":
                var history = medicine.Outlook.History;
                text = $"Historical weekly demand changes from {Number(history[0].Demand)} units " +
                    $"(week ending {Date(history[0].WeekEnding)}) to {Number(history[^1].Demand)} units " +
                    $"(week ending {Date(history[^1].WeekEnding)}). " +
                    $"The fitted weekly-demand trend is {Number(medicine.Outlook.WeeklyTrend)} additional units per week. " +
                    $"These {history.Count} generated observations do not establish clinical validation or explain a real supplier's behaviour.";
                sourceKinds = ["history"];
                break;
            case "drivers":
                var first = medicine.Outlook.Forecast[0];
                var shortage = medicine.Outlook.Forecast.FirstOrDefault(week => week.NetStock <= 0);
                var gaps = medicine.Outlook.Forecast.Where(week => week.PlannedReceipts == 0).Select(week => week.Week);
                text = $"Each week's projected balance is previous balance + planned receipts - fitted demand. " +
                    $"Week 1: {Number(medicine.Stock.OnHand)} + {Number(first.PlannedReceipts)} - {Number(first.Demand)} " +
                    $"= {Number(first.NetStock)} units.\n" +
                    (medicine.Planning is { } planning
                        ? string.Join(" ", planning.Signals.Where(s => s.KnownAt <= medicine.Outlook.AsOf).Select(s => s.Summary)) + " " +
                            "Replenishment is explicitly assumed unless identified as confirmed. "
                        : $"The scenario scripts no receipts in weeks {string.Join(", ", gaps)}. " +
                          "That interruption is supplied by the synthetic scenario, not discovered by AI. ") +
                    (shortage is null ? "No weekly shortfall is projected in 26 weeks. "
                        : $"The first projected weekly shortfall is in week {shortage.Week}. ") +
                    "An actual supplier failure or root cause cannot be established from these synthetic inputs.";
                sourceKinds = ["stock", "forecast", "history"];
                break;
            default:
                text = medicine.Outlook.Limitations + "\n" +
                    "Required for real assurance: uncensored demand including unmet requests, dated stock movements, " +
                    "purchase orders, actual deliveries and supplier commitments, with substantially longer history. " +
                    "The app does not currently have these real feeds. No clinical, procurement or regulatory action is authorised by this chat.";
                sourceKinds = ["forecast", "history"];
                break;
        }
        return new("replay", true, prefix + text, medicine.Id, medicine.Stock.ObservedAt,
            sourceKinds.Select(kind => Source(medicine, kind)).ToArray());
    }

    private static ChatAnswer Unsupported(string answer, string? medicineId) =>
        new("replay", false, answer, medicineId, MedicineCatalog.Snapshot()[0].Stock.ObservedAt, []);

    private static ChatSource Source(MedicineAvailabilityInfo item, string kind) => new(
        $"{item.Id}/{kind}", $"{item.Product.Name}: {kind}",
        kind == "stock" ? "Same generated stock snapshot as the dashboard; no live inventory feed."
            : kind == "history" ? $"{item.Outlook.History.Count} generated weekly demand/receipt/lead-time observations; not operational records."
                : "Same 26-week fitted-demand forecast as the dashboard; planned receipts and interruptions are synthetic.",
        item.Stock.ObservedAt);

    private static MedicineAvailabilityInfo[] FindMedicines(string text, IReadOnlyList<MedicineAvailabilityInfo> data) => data
        .Where(item => Regex.IsMatch(text, $@"\b({Regex.Escape(item.Product.Name)}|{Regex.Escape(item.Id)})\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)).ToArray();

    private static string Normalise(string text, IReadOnlyList<MedicineAvailabilityInfo> data)
    {
        foreach (var medicine in FindMedicines(text, data))
            text = Regex.Replace(text, $@"\b({Regex.Escape(medicine.Product.Name)}|{Regex.Escape(medicine.Id)})\b",
                "this medicine", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        text = Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{N}\s]", "");
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text.StartsWith("please ", StringComparison.Ordinal) ? text[7..] : text;
    }

    private static string? Intent(string text)
    {
        if (Matches(text, @"^(which medicines (could|will|may|are forecast to) (run short|run out)( within (eight|\d+) weeks)?|show (me )?(all )?medicines at risk( within (eight|\d+) weeks)?)$")) return "portfolio";
        if (Matches(text, @"^(how long (will|does) (current |the |this medicines? )?stock last( if no deliveries arrive| without deliveries)?|how many days of (stock|supply)( do we have| are left)?|what is (the )?stock cover( for this medicine)?)$")) return "cover";
        if (Matches(text, @"^(when is (the )?next (planned )?delivery( for this medicine)?( and how many units are expected)?|what about (the )?(next )?(planned )?delivery)$")) return "delivery";
        if (Matches(text, @"^(how has demand( for this medicine)? changed( over the historical period)?|show (me )?(the )?demand (history|trend)( for this medicine)?|what about demand)$")) return "demand";
        if (Matches(text, @"^(why is (this medicines?|the) (projected )?stock (falling|declining)|explain (this medicines? )?(forecast|shortage)( for this medicine)?|what is driving (the |this medicines? )?(projected )?(shortfall|shortage))$")) return "drivers";
        if (Matches(text, @"^(which (assumptions|assumptions or missing data) make this forecast uncertain|what (are|about) (the )?(assumptions|limitations|uncertainties|missing data)|how reliable is (this |the )?forecast)$")) return "limits";
        return null;
    }

    private static bool Matches(string value, string pattern) =>
        Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static string Number(decimal value) => value.ToString("#,0.##", CultureInfo.GetCultureInfo("en-GB"));
    private static string Date(DateTimeOffset value) => value.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-GB"));
}
