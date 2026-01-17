namespace TimescaleCsvApi.Domain;

public sealed class ResultEntity
{
	public long Id { get; set; }

	public string FileName { get; set; } = null!;

	public double DateDeltaSeconds { get; set; }

	public DateTime StartDate { get; set; }

	public double AvgExecutionTime { get; set; }

	public double AvgValue { get; set; }

	public double MedianValue { get; set; }

	public double MinValue { get; set; }

	public double MaxValue { get; set; }
}
