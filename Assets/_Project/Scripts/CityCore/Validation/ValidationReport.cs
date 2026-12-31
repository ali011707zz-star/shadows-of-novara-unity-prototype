using System;
using System.Collections.Generic;
using Novara.CityData;

namespace Novara.CityValidator
{
    public enum ValidationSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    [Serializable]
    public sealed class ValidationIssue
    {
        public string ruleId = "";
        public ValidationSeverity severity;
        public string entityId = "";
        public string chunkKey = "";
        public Vec2Dto locationXZ;
        public string message = "";
        public string suggestedFix = "";

        public override string ToString()
        {
            string tag = severity == ValidationSeverity.Error ? "ERROR"
                : severity == ValidationSeverity.Warning ? "WARN" : "INFO";
            return $"[{tag}] {ruleId} ({entityId}@{chunkKey}): {message}";
        }
    }

    public sealed class ValidationReport
    {
        public string schemaVersion = "1.1.0";
        public string scope = "";
        public List<ValidationIssue> Issues { get; } = new List<ValidationIssue>();

        public int ErrorCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Issues.Count; i++) if (Issues[i].severity == ValidationSeverity.Error) c++;
                return c;
            }
        }

        public int WarningCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Issues.Count; i++) if (Issues[i].severity == ValidationSeverity.Warning) c++;
                return c;
            }
        }

        public int InfoCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Issues.Count; i++) if (Issues[i].severity == ValidationSeverity.Info) c++;
                return c;
            }
        }

        public bool Passed => ErrorCount == 0;

        public void Add(
            string ruleId,
            ValidationSeverity severity,
            string entityId,
            string chunkKey,
            Vec2Dto locXZ,
            string message,
            string suggestedFix = "")
        {
            Issues.Add(new ValidationIssue
            {
                ruleId = ruleId,
                severity = severity,
                entityId = entityId ?? "",
                chunkKey = chunkKey ?? "",
                locationXZ = locXZ,
                message = message,
                suggestedFix = suggestedFix ?? ""
            });
        }

        public bool HasRule(string ruleId)
        {
            for (int i = 0; i < Issues.Count; i++)
                if (Issues[i].ruleId == ruleId) return true;
            return false;
        }
    }
}
