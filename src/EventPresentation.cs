using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace DeskCalendar {
    // Pure presentation mapping: event fields enter, display fields leave.
    internal static class EventPresentation {
        static readonly CultureInfo En=CultureInfo.GetCultureInfo("en-US");
        static readonly Color Neutral=Color.FromArgb(96,165,250);
        public static List<CalendarEvent> Upcoming(IEnumerable<CalendarEvent> events,DateTimeOffset now,int limit) {
            return events.Where(item=>item.End>now||item.Start>=now).OrderBy(item=>item.Start).Take(Math.Max(0,limit)).ToList();
        }
        public static string Title(CalendarEvent item) { return String.IsNullOrWhiteSpace(item.Title)?"(Untitled event)":item.Title; }
        public static string Location(CalendarEvent item) { return String.IsNullOrWhiteSpace(item.Location)?"":item.Location.Replace('\r',' ').Replace('\n',' '); }
        public static Color Accent(CalendarEvent item) {
            string hex=item.AccentHex??""; int rgb;
            if(hex.Length==7&&hex[0]=='#'&&Int32.TryParse(hex.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))
                return Color.FromArgb((rgb>>16)&255,(rgb>>8)&255,rgb&255);
            return Neutral;
        }
        public static string TimeLabel(CalendarEvent item) {
            var start=item.Start.ToLocalTime();var end=item.End.ToLocalTime();
            string day=start.ToString("dd MMM",En).ToUpperInvariant();
            if(item.AllDay) {
                var last=end.Date.AddDays(-1); // date-only end is exclusive
                return day+(last>start.Date?"–"+last.ToString("dd MMM",En).ToUpperInvariant():"")+"  ·  ALL DAY";
            }
            return day+"  ·  "+start.ToString("HH:mm",En)+"–"+(start.Date!=end.Date?end.ToString("dd MMM HH:mm",En):end.ToString("HH:mm",En));
        }
        public static void SelfTest() {
            var start=new DateTimeOffset(2030,8,2,14,0,0,TimeSpan.Zero);
            var item=new CalendarEvent{Title="Synthetic / unchanged",Location="Studio Z",Start=start,End=start.AddHours(1),AccentHex="#123456"};
            if(Title(item)!=item.Title||Location(item)!=item.Location||Accent(item).ToArgb()!=Color.FromArgb(18,52,86).ToArgb())throw new InvalidOperationException("Data-driven presentation test failed.");
            item.Title="";item.Location="";item.AccentHex="invalid";
            if(Title(item)!="(Untitled event)"||Location(item)!=""||Accent(item).ToArgb()!=Neutral.ToArgb())throw new InvalidOperationException("Presentation defaults test failed.");
            var past=new CalendarEvent{Start=start.AddHours(-2),End=start.AddHours(-1)};
            if(Upcoming(new[]{past,item},start,4).Count!=1)throw new InvalidOperationException("Upcoming filter test failed.");
        }
    }
}
