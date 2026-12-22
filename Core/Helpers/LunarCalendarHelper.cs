using System.Globalization;

namespace WinCal.Core.Helpers;

/// <summary>
/// 农历计算工具：基于 ChineseLunisolarCalendar
/// </summary>
public static class LunarCalendarHelper
{
    private static readonly ChineseLunisolarCalendar _calendar = new();

    // 农历月份名称
    private static readonly string[] _monthNames =
    {
        "", "1st Month", "2nd Month", "3rd Month", "4th Month", "5th Month", "6th Month",
        "7th Month", "8th Month", "9th Month", "10th Month", "11th Month", "12th Month"
    };

    // 农历日期名称
    private static readonly string[] _dayNames =
    {
        "", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th", "9th", "10th",
        "11th", "12th", "13th", "14th", "15th", "16th", "17th", "18th", "19th", "20th",
        "21st", "22nd", "23rd", "24th", "25th", "26th", "27th", "28th", "29th", "30th"
    };

    // 重要农历节日（月*100+日 -> 名称）
    private static readonly Dictionary<int, string> _festivals = new()
    {
        { 101, "Spring Festival" }, { 115, "Lantern Festival" }, { 505, "Dragon Boat Festival" },
        { 707, "Qixi Festival" }, { 815, "Mid-Autumn Festival" }, { 909, "Double Ninth Festival" },
        { 1230, "New Year's Eve" }
    };

    /// <summary>
    /// 获取指定日期的农历显示文本
    /// </summary>
    public static string GetLunarDateText(DateTime date)
    {
        try
        {
            // 检查日期是否在农历支持范围内
            if (date < _calendar.MinSupportedDateTime || date > _calendar.MaxSupportedDateTime)
                return string.Empty;

            int month = _calendar.GetMonth(date);
            int day = _calendar.GetDayOfMonth(date);

            // 检查是否为闰月
            int leapMonth = _calendar.GetLeapMonth(_calendar.GetYear(date));
            bool isLeapMonth = leapMonth > 0 && month == leapMonth;

            // 检查是否是节日
            int normalMonth = leapMonth > 0 && month >= leapMonth ? month - 1 : month;
            int key = normalMonth * 100 + day;

            if (_festivals.TryGetValue(key, out var festival))
                return festival;

            // 初一显示月份名，其他显示日期名
            if (day == 1)
            {
                string prefix = isLeapMonth ? "Leap " : "";
                return prefix + _monthNames[normalMonth];
            }

            return _dayNames[day];
        }
        catch
        {
            return string.Empty;
        }
    }
}
