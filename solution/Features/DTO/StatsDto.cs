namespace csharp.Features.DTO;

public class StatsOverviewDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int Volume { get; set; }
    public decimal Gmv { get; set; }
    public double ApprovalRate { get; set; }
    public double DeclineRate { get; set; }
    public List<MerchantRiskRowDto> TopRiskMerchants { get; set; } = new();
}

public class MerchantRiskRowDto
{
    public string MerchantId { get; set; } = string.Empty;
    public string? MerchantCategoryCode { get; set; }
    public int TxCount { get; set; }
    public decimal Gmv { get; set; }
    public double DeclineRate { get; set; }
}

public class TransactionsTimeSeriesDto
{
    public List<TransactionsTimePointDto> Points { get; set; } = new();
}

public class TransactionsTimePointDto
{
    public DateTime BucketStart { get; set; }
    public int TxCount { get; set; }
    public decimal Gmv { get; set; }
    public double ApprovalRate { get; set; }
    public double DeclineRate { get; set; }
}

public class RuleMatchStatsDto
{
    public List<RuleMatchRowDto> Items { get; set; } = new();
}

public class RuleMatchRowDto
{
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int Matches { get; set; }
    public int UniqueUsers { get; set; }
    public int? UniqueMerchants { get; set; }
    public double ShareOfDeclines { get; set; }
}

public class MerchantRiskStatsDto
{
    public List<MerchantRiskRowDto> Items { get; set; } = new();
}

public class UserRiskProfileDto
{
    public Guid UserId { get; set; }
    public int TxCount_24h { get; set; }
    public decimal Gmv_24h { get; set; }
    public int DistinctDevices_24h { get; set; }
    public int DistinctIps_24h { get; set; }
    public int DistinctCities_24h { get; set; }
    public double DeclineRate_30d { get; set; }
    public DateTime? LastSeenAt { get; set; }
}