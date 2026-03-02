using System;
using System.Collections.Generic;
using System.Linq;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Web.ViewModel
{
    public class EventViewModel
    {
        public int Id { get; set; }
        public string? EventName { get; set; }
        public string? EventStartDate { get; set; }

        public bool? IsRegistration { get; set; }

        public string? meetingType { get; set; }

        public DateTime? StartDate
        {
            get
            {
                if (!string.IsNullOrEmpty(EventStartDate))
                {
                    return Convert.ToDateTime($"{EventStartDate} {EventStartTime}");
                }
                return null;
            }
        }

        public string? EventStartTime { get; set; }
        public string? EventEndTime { get; set; }

        public DateTime? EndDate
        {
            get
            {
                if (!string.IsNullOrEmpty(EventEndDate))
                {
                    return Convert.ToDateTime($"{EventEndDate} {EventEndTime}");
                }
                return null;
            }
        }

        public string? EventEndDate { get; set; }
        public string? Location { get; set; }
        public List<string>? Organizers { get; set; }
        public List<string>? Registrations { get; set; }
        public string? currentRegCount { get; set; }
        public string? AttdMxCount { get; set; }
        public string? CreatedByPIN { get; set; }

        /// <summary>
        /// Takes an event object and return EventViewModel
        /// </summary>
        public static EventViewModel CreateViewModel(Event evnt)
        {
            // TODO: this current code is with the understanding that there will only be one session and one pattern per event
            var patterns = new List<Pattern>(evnt.Patterns);
            var session = new List<Session>(patterns[0].Sessions);
            var attendees = new List<Attendance>(session[0].Attendances);
            var registrants = new List<Registration>(evnt.Registrations);
            var maxCount = new List<EventMaxCount>(evnt.EventMaxCount);
            var currRegCount = evnt.Registrations.Count;
            int registrationCount = 0;

            var registerees = new List<string>();
            foreach (var regs in registrants)
            {
                if (regs.RoleCode != null && regs.RoleCode.ToLower() == "part")
                {
                    registerees.Add(regs.Person?.SSA_PIN ?? string.Empty);
                }
            }

            var isRegistration = currRegCount > 0;
            if (maxCount.Count > 0)
            {
                registrationCount = maxCount[0].eventMaxCount;
            }

            var organizers = new List<string>();
            foreach (var att in attendees)
            {
                if (att.RoleCode.ToLower() == "mdrt")
                {
                    organizers.Add(att.Person?.SSA_PIN ?? string.Empty);
                }
            }

            return new EventViewModel
            {
                Id = evnt.Id,
                EventEndDate = patterns[0].EndDate?.ToShortDateString(),
                EventEndTime = patterns[0].EndDate?.ToShortTimeString(),
                EventStartDate = patterns[0].StartDate.ToShortDateString(),
                EventStartTime = patterns[0].StartDate.ToShortTimeString(),
                Location = session[0].Location,
                EventName = evnt.EventName,
                Organizers = organizers,
                IsRegistration = isRegistration,
                AttdMxCount = registrationCount.ToString(),
                currentRegCount = registerees.Count.ToString()
            };
        }
    }
}
