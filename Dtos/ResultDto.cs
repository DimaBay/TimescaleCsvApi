namespace TimescaleCsvApi.Dtos;

public sealed class ResultDto
{
	public string FileName { get; set; } = default!;
	public DateTime StartDate { get; set; }
	public double DateDeltaSeconds { get; set; }
	public double AvgExecutionTime { get; set; }
	public double AvgValue { get; set; }
	public double MedianValue { get; set; }
	public double MinValue { get; set; }
	public double MaxValue { get; set; }
}
