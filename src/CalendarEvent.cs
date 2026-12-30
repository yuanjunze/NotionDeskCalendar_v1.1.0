using System;

namespace DeskCalendar {
    // Provider data only. No UI or account-specific knowledge.
    internal sealed class CalendarEvent {
        public string Title = "", Location = "", ColorId = "", AccentHex = "";
        public DateTimeOffset Start, End;
        public bool AllDay;
    }
}
