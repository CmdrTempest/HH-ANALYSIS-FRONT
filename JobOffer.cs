using System;

namespace hh_analysis_frontend;

public class JobOffer
{
    public Guid JobOfferId { get; set; }
    public string? HhId { get; set; }
    public string? Title { get; set; }
    public string? Url { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset? ParsedAt { get; set; }
    public string? Description { get; set; }
    public decimal? SalaryFrom { get; set; }
    public decimal? SalaryTo { get; set; }
    public string? SalaryCurrency { get; set; }
    public string? EmployerName { get; set; }
    public string? EmployerId { get; set; }
    public string? AreaName { get; set; }
    public string? Experience { get; set; }
    public string? Employment { get; set; }
    public string? Schedule { get; set; }
    public string? Skills { get; set; }

    public string SalaryDisplay
    {
        get
        {
            if (SalaryFrom.HasValue && SalaryTo.HasValue)
            {
                return $"{SalaryFrom:0} - {SalaryTo:0} {SalaryCurrency}".Trim();
            }

            if (SalaryFrom.HasValue)
            {
                return $"from {SalaryFrom:0} {SalaryCurrency}".Trim();
            }

            if (SalaryTo.HasValue)
            {
                return $"to {SalaryTo:0} {SalaryCurrency}".Trim();
            }

            return string.Empty;
        }
    }
}

