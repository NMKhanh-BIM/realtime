using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace NMK;

/// <summary>Converter chuyển revit_status thành màu hiển thị.</summary>
public class RevitStatusColorConverter : IValueConverter
{
  public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
  {
    var status = value as string;
    return status switch
    {
      "pending" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 152, 0)), // Orange
      "completed" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)), // Green
      "failed" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 67, 54)), // Red
      "cancelled" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(158, 158, 158)), // Gray
      _ => new SolidColorBrush(System.Windows.Media.Color.FromRgb(189, 189, 189)) // Light Gray
    };
  }

  public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
  {
    throw new NotImplementedException();
  }
}

/// <summary>Converter format datetime thành dạng dễ đọc.</summary>
public class DateTimeFormatConverter : IValueConverter
{
  public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
  {
    if (value is DateTimeOffset dto)
    {
      var local = dto.ToLocalTime();
      var now = DateTimeOffset.Now;
      var diff = now - local;

      if (diff.TotalSeconds < 60)
        return "vừa xong";
      if (diff.TotalMinutes < 60)
        return $"{(int)diff.TotalMinutes} phút trước";
      if (diff.TotalHours < 24)
        return $"{(int)diff.TotalHours} giờ trước";
      if (diff.TotalDays < 7)
        return $"{(int)diff.TotalDays} ngày trước";
      
      return local.ToString("dd/MM/yyyy HH:mm");
    }
    return "";
  }

  public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
  {
    throw new NotImplementedException();
  }
}
