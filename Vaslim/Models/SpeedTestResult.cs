namespace Vaslim.Models;

public sealed record SpeedTestResult(bool IsOnline, double DownloadMbps, double UploadMbps);
