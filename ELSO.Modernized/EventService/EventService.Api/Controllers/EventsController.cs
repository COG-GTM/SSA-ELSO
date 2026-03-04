using Microsoft.AspNetCore.Mvc;
using EventService.Core.Services;
using EventService.Model;

namespace EventService.Api.Controllers;

/// <summary>
/// API controller for Event CRUD operations.
/// Modernized from legacy ELSO.Web.Controllers.EventsController (Web API 5.2.3).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _service;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IEventService service, ILogger<EventsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>
    /// GET: api/Events — Returns all events ordered by start date descending
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult Get()
    {
        try
        {
            var events = _service.GetAll();
            _logger.LogInformation("Retrieved {Count} events", events.Count());
            return Ok(new { data = events });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving events");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving events." });
        }
    }

    /// <summary>
    /// GET: api/Events/{id} — Returns a single event by ID
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Get(int id)
    {
        if (id <= 0)
            return BadRequest(new { error = "id must be greater than zero" });

        try
        {
            var evnt = _service.GetEventByUID(id);
            if (evnt == null)
                return NotFound(new { error = $"Event with id {id} not found" });

            return Ok(evnt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving the event." });
        }
    }

    /// <summary>
    /// GET: api/Events/past — Returns past events
    /// </summary>
    [HttpGet("past")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult PastEvents()
    {
        try
        {
            var pastEvents = _service.GetPastEvents();
            return Ok(new { data = pastEvents });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving past events");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving events." });
        }
    }

    /// <summary>
    /// GET: api/Events/upcoming — Returns upcoming meetings (within 21 days)
    /// </summary>
    [HttpGet("upcoming")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult UpcomingMeetings()
    {
        try
        {
            var upcomingEvents = _service.UpcomingMeetings();
            return Ok(new { data = upcomingEvents });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving upcoming meetings");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving events." });
        }
    }

    /// <summary>
    /// POST: api/Events — Creates a new event
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Post([FromBody] Event evnt)
    {
        if (evnt == null)
            return BadRequest(new { error = "Event data is required" });

        if (string.IsNullOrWhiteSpace(evnt.EventName))
            return BadRequest(new { error = "Event name is required" });

        try
        {
            _service.Save(evnt);
            _logger.LogInformation("Event created: {EventName} (ID: {EventId})", evnt.EventName, evnt.Id);
            return CreatedAtAction(nameof(Get), new { id = evnt.Id }, evnt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating event");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while creating the event." });
        }
    }

    /// <summary>
    /// PUT: api/Events/{id} — Updates an existing event
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Put(int id, [FromBody] Event evnt)
    {
        if (id <= 0)
            return BadRequest(new { error = "id must be greater than zero" });

        if (evnt == null)
            return BadRequest(new { error = "Event data is required" });

        evnt.Id = id;

        try
        {
            _service.Save(evnt);
            _logger.LogInformation("Event updated: {EventId}", id);
            return Ok(evnt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while updating the event." });
        }
    }

    /// <summary>
    /// DELETE: api/Events/{id} — Deletes an event and all related entities
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        if (id <= 0)
            return BadRequest(new { error = "id must be greater than zero" });

        try
        {
            var result = _service.deleteEvent(id);
            if (result == "Success")
            {
                _logger.LogInformation("Event deleted: {EventId}", id);
                return Ok(new { message = result });
            }
            else
            {
                return NotFound(new { error = result });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while deleting the event." });
        }
    }

    /// <summary>
    /// GET: api/Events/attendees?id={id} — Returns participants for an event
    /// </summary>
    [HttpGet("attendees")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAttendees([FromQuery] int id)
    {
        try
        {
            var people = _service.GetAttendees(id);
            return Ok(new { data = people });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving attendees for event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving attendees." });
        }
    }

    /// <summary>
    /// GET: api/Events/allattendees?id={id} — Returns all attendees (all roles) for an event
    /// </summary>
    [HttpGet("allattendees")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAllAttendees([FromQuery] int id)
    {
        try
        {
            var people = _service.GetAllAttendees(id);
            return Ok(new { data = people });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all attendees for event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving attendees." });
        }
    }

    /// <summary>
    /// GET: api/Events/registerees?id={id} — Returns participant registrants for an event
    /// </summary>
    [HttpGet("registerees")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetRegisterees([FromQuery] int id)
    {
        try
        {
            var people = _service.GetRegisterees(id);
            return Ok(new { data = people });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving registerees for event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving registerees." });
        }
    }

    /// <summary>
    /// GET: api/Events/allregisterees?id={id} — Returns all registrants for an event
    /// </summary>
    [HttpGet("allregisterees")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAllRegisterees([FromQuery] int id)
    {
        try
        {
            var people = _service.GetAllRegisterees(id);
            return Ok(new { data = people });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all registerees for event {EventId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred while retrieving registerees." });
        }
    }

    /// <summary>
    /// POST: api/Events/{eventId}/signin/{personId} — Signs a person into an event
    /// </summary>
    [HttpPost("{eventId:int}/signin/{personId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult SignIn(int eventId, int personId)
    {
        try
        {
            var result = _service.SignIn(eventId, personId);
            if (result)
                return Ok(new { message = "Sign-in successful" });
            else
                return BadRequest(new { error = "Sign-in failed. Event or person not found." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing in person {PersonId} to event {EventId}", personId, eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred during sign-in." });
        }
    }

    /// <summary>
    /// POST: api/Events/{eventId}/register/{personId} — Registers a person for an event
    /// </summary>
    [HttpPost("{eventId:int}/register/{personId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Register(int eventId, int personId, [FromQuery] bool isOrganizer = false)
    {
        try
        {
            var result = _service.Register(eventId, personId, isOrganizer);
            if (string.IsNullOrEmpty(result))
                return Ok(new { message = "Registration successful" });
            else
                return BadRequest(new { error = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering person {PersonId} to event {EventId}", personId, eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred during registration." });
        }
    }

    /// <summary>
    /// POST: api/Events/{eventId}/unregister/{personId} — Unregisters a person from an event
    /// </summary>
    [HttpPost("{eventId:int}/unregister/{personId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Unregister(int eventId, int personId)
    {
        try
        {
            var result = _service.Unregister(eventId, personId);
            if (string.IsNullOrEmpty(result))
                return Ok(new { message = "Unregistration successful" });
            else
                return BadRequest(new { error = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unregistering person {PersonId} from event {EventId}", personId, eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred during unregistration." });
        }
    }

    /// <summary>
    /// GET: api/Events/{eventId}/issignedin/{personId} — Checks if a person is signed in
    /// </summary>
    [HttpGet("{eventId:int}/issignedin/{personId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult IsSignedIn(int eventId, int personId)
    {
        try
        {
            var result = _service.IsSignedIn(eventId, personId);
            return Ok(new { isSignedIn = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking sign-in status for person {PersonId}, event {EventId}", personId, eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred." });
        }
    }

    /// <summary>
    /// GET: api/Events/{eventId}/isregistered/{personId} — Checks if a person is registered
    /// </summary>
    [HttpGet("{eventId:int}/isregistered/{personId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult IsRegistered(int eventId, int personId)
    {
        try
        {
            var result = _service.IsRegister(eventId, personId);
            return Ok(new { isRegistered = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking registration status for person {PersonId}, event {EventId}", personId, eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred." });
        }
    }

    /// <summary>
    /// GET: api/Events/{eventId}/registrationcount — Returns registration count status
    /// </summary>
    [HttpGet("{eventId:int}/registrationcount")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult RegistrationCount(int eventId)
    {
        try
        {
            var result = _service.registrationCount(eventId);
            return Ok(new { message = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting registration count for event {EventId}", eventId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An error occurred." });
        }
    }
}
