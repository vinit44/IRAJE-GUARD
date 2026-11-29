using System.Text.RegularExpressions;

namespace IrajeGuard;

// Represents the result of risk analysis
public record RiskResult(
    int Score,
    string Level,
    string Explanation
);

public static class RiskEngine
{
    public static RiskResult Analyze(
        string command,
        DateTime utcTime)
    {
        int score = 0;

        var explanations = new List<string>();

        // Add risk contribution and explanation
        void AddRisk(int weight, string reason)
        {
            score += weight;

            explanations.Add(
                $"+{weight}: {reason}"
            );
        }

        // Feature 1: Destructive operation
        if (Regex.IsMatch(
            command,
            @"\b(drop|truncate|delete|shutdown|rm|format)\b",
            RegexOptions.IgnoreCase))
        {
            AddRisk(
                65,
                "Potential destructive operation detected"
            );
        }

        // Feature 2: Privilege modification
        if (Regex.IsMatch(
            command,
            @"\b(sudo|runas|grant|chmod|chown)\b",
            RegexOptions.IgnoreCase))
        {
            AddRisk(
                45,
                "Privilege escalation or modification signal"
            );
        }

        // Feature 3: Sensitive resource access
        if (Regex.IsMatch(
            command,
            @"password|credential|secret|/etc/shadow|\.ssh",
            RegexOptions.IgnoreCase))
        {
            AddRisk(
                25,
                "Sensitive resource or credential-related signal"
            );
        }

        // Feature 4: Off-hours activity
        // Convert UTC into Indian Standard Time
        DateTime indiaTime =
            utcTime.AddMinutes(330);

        if (indiaTime.Hour < 9 ||
            indiaTime.Hour >= 18)
        {
            AddRisk(
                10,
                "Activity outside business hours (9 AM to 6 PM IST)"
            );
        }

        // Ensure risk never exceeds 100
        if (score > 100)
        {
            score = 100;

            explanations.Add(
                "Total risk score capped at 100"
            );
        }

        // Risk classification
        string level = score >= 70
            ? "High"
            : score >= 40
                ? "Medium"
                : "Low";

        // Generate human-readable explanation
        string explanation =
            explanations.Count == 0
                ? "No configured risk signals detected"
                : string.Join("; ", explanations);

        return new RiskResult(
            score,
            level,
            explanation
        );
    }
}