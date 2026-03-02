using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ELSO.Modernized.Services;
using ELSO.Modernized.Model;
using ELSO.Modernized.Web.ViewModel;
using ELSO.Modernized.Web.Services;

namespace ELSO.Modernized.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _service;
        private readonly IPersonService _pservice;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<EventsController> _logger;

        public EventsController(IEventService service, IPersonService pservice, ICurrentUserService currentUser, ILogger<EventsController> logger)
        {
            _service = service;
            _pservice = pservice;
            _currentUser = currentUser;
            _logger = logger;
        }

        // GET: api/Events
        [HttpGet]
        public IActionResult Get()
        {
            try
            {
                var eventVMs = _service.GetAll()
                    .Select(a => EventViewModel.CreateViewModel(a))
                    .ToList()
                    .OrderByDescending(a => a.StartDate);

                return Ok(new { data = eventVMs.ToArray() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving events");
                return StatusCode(500, "Error retrieving events");
            }
        }

        [HttpGet("PastEvents")]
        public IActionResult PastEvents()
        {
            try
            {
                var pastEvents = _service.GetPastEvents()
                    .Select(a => EventViewModel.CreateViewModel(a))
                    .ToList()
                    .OrderByDescending(a => a.StartDate);

                return Ok(new { data = pastEvents.ToArray() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving past events");
                return StatusCode(500, "Error retrieving events");
            }
        }

        [HttpGet("UpcomingMeetings")]
        public IActionResult UpcomingMeetings()
        {
            try
            {
                var upcomingEvents = _service.UpcomingMeetings()
                    .Select(a => EventViewModel.CreateViewModel(a))
                    .ToList()
                    .OrderBy(a => a.StartDate);

                return Ok(new { data = upcomingEvents.ToArray() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving upcoming meetings");
                return StatusCode(500, "Error retrieving events");
            }
        }

        [HttpGet("GetEventByOrganizer")]
        public IActionResult GetEventByOrganizer()
        {
            try
            {
                var pin = _currentUser.GetPin();
                var person = _pservice.getUserInfobyPIN(pin);
                IEnumerable<EventViewModel>? events = null;

                if (person != null)
                {
                    events = _pservice.GetOrganizerEvents(person.Id)
                        .Select(a => EventViewModel.CreateViewModel(a))
                        .ToList()
                        .OrderByDescending(a => a.StartDate);
                }

                return Ok(new { data = events?.ToArray() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organizer events");
                return StatusCode(500, "Error retrieving events");
            }
        }

        // GET: api/Events/5
        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            if (id <= 0)
                return BadRequest("id must be greater than zero");

            try
            {
                var evntModel = _service.GetEventByUID(id);
                if (evntModel == null)
                    return StatusCode(204, "Error retrieving event");

                var evnt = EventViewModel.CreateViewModel(evntModel);
                return Ok(evnt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving event {EventId}", id);
                return StatusCode(204, "Error retrieving event");
            }
        }

        [HttpPost("AddOrganizer")]
        public IActionResult AddOrganizer(int eventId, string pin)
        {
            try
            {
                if (!string.IsNullOrEmpty(pin) && eventId != 0)
                {
                    var person = _pservice.getUserInfobyPIN(pin);
                    _logger.LogInformation("Organizer added: {Pin} to event {EventId}", pin, eventId);
                }
                return StatusCode(201, "Success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to add organizer");
                return StatusCode(500, "Unable to add organizer");
            }
        }

        // POST: api/Events
        [HttpPost]
        public IActionResult Post([FromBody] EventViewModel evnt)
        {
            if (evnt.EventEndDate == null)
            {
                evnt.EventEndDate = evnt.EventStartDate;
            }
            if (Convert.ToDateTime(evnt.StartDate) < DateTime.Now)
            {
                return StatusCode(500, "Cannot create meeting for a past date");
            }
            if (evnt.EndDate <= evnt.StartDate)
            {
                return StatusCode(500, "Cannot create meeting for invalid end time.");
            }

            var startDate = Convert.ToDateTime($"{evnt.EventStartDate} {evnt.EventStartTime}");
            var endDate = Convert.ToDateTime($"{evnt.EventEndDate} {evnt.EventEndTime}");
            List<Attendance> atts = new List<Attendance>();
            List<Registration> registers = new List<Registration>();
            List<EventMaxCount>? eventMaxCount = null;

            try
            {
                var pin = _currentUser.GetPin();
                evnt.Organizers = evnt.Organizers ?? new List<string>();
                evnt.Organizers.Add(pin);

                foreach (var organizerPin in evnt.Organizers)
                {
                    if (organizerPin != null)
                    {
                        var person = _pservice.getUserInfobyPIN(organizerPin);
                        if (person == null) continue;

                        var att = new Attendance { PersonId = person.Id, RoleCode = "MDRT", CreatedDate = DateTime.Now };
                        if (evnt.IsRegistration == true)
                        {
                            var regs = new Registration { PersonId = person.Id, RoleCode = "MDRT", EventId = evnt.Id, AssignmentDate = DateTime.Now };
                            registers.Add(regs);
                        }
                        atts.Add(att);
                    }
                }

                if (!string.IsNullOrEmpty(evnt.AttdMxCount) && Convert.ToInt16(evnt.AttdMxCount) > 0)
                {
                    eventMaxCount = new List<EventMaxCount> { new EventMaxCount { RoleCode = "MDRT", eventMaxCount = Convert.ToInt16(evnt.AttdMxCount), CreatedDate = DateTime.Now } };
                }

                var sess = new Session
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    Location = evnt.Location,
                    OriginalStartDate = startDate,
                    Attendances = atts
                };

                var patt = new Pattern
                {
                    StartDate = startDate,
                    PatternCount = 1,
                    PatternStartCount = 1,
                    PatternTypeId = 1,
                    Sessions = new List<Session> { sess },
                    CreatedDate = DateTime.Now,
                    EndDate = endDate
                };

                var newEvent = new Event
                {
                    EventName = evnt.EventName ?? "Untitled Event",
                    ETypeCode = "MTMG",
                    Registrations = registers,
                    EventMaxCount = eventMaxCount ?? new List<EventMaxCount>(),
                    Patterns = new List<Pattern> { patt },
                    CreatedDate = DateTime.Now,
                };

                _service.Save(newEvent);

                _logger.LogInformation("Event created: {EventName} by {Pin}", evnt.EventName, pin);

                return StatusCode(201, "Success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to create event");
                return StatusCode(500, "Unable to create event");
            }
        }

        [HttpGet("GetAttendees")]
        public IActionResult GetAttendees(int id)
        {
            try
            {
                var people = _service.GetAttendees(id)
                    .Select(a => PersonViewModel.CreateViewModel(a))
                    .ToList()
                    .OrderBy(a => a.FirstName);

                return Ok(new { data = people.ToArray() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving attendees");
                return StatusCode(204, "Error retrieving event");
            }
        }

        [HttpGet("GetAllAttendees")]
        public IActionResult GetAllAttendees(int id)
        {
            try
            {
                var people = _service.GetAllAttendees(id)
                    .Select(a => PersonViewModel.CreateViewModel(a))
                    .OrderBy(a => a.FirstName)
                    .ToList();

                return Ok(new { data = people });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all attendees");
                return StatusCode(204, "Error retrieving event");
            }
        }

        [HttpGet("GetRegisterees")]
        public IActionResult GetRegisterees(int id)
        {
            try
            {
                var people = _service.GetRegisterees(id)
                    .Select(a => PersonViewModel.CreateViewModel(a))
                    .ToList()
                    .OrderBy(a => a.FirstName);

                return Ok(new { data = people });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving registerees");
                return StatusCode(204, "Error retrieving event");
            }
        }

        [HttpGet("GetAllRegisterees")]
        public IActionResult GetAllRegisterees(int id)
        {
            try
            {
                var people = _service.GetAllRegisterees(id)
                    .Select(a => PersonViewModel.CreateViewModel(a))
                    .OrderBy(a => a.FirstName)
                    .ToList();

                return Ok(new { data = people });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all registerees");
                return StatusCode(204, "Error retrieving event");
            }
        }

        // PUT: api/Events/5
        [HttpPut("{id}")]
        public void Put(int id, [FromBody] string value)
        {
        }
    }
}
