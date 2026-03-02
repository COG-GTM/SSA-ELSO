using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ELSO.Modernized.Services;
using ELSO.Modernized.Model;
using ELSO.Modernized.Web.ViewModel;
using ELSO.Modernized.Web.Services;

namespace ELSO.Modernized.Web.Controllers
{
    public class EventController : Controller
    {
        private readonly IEventService _service;
        private readonly IPersonService _pservice;
        private readonly ICurrentUserService _currentUser;

        public EventController(IEventService service, IPersonService pservice, ICurrentUserService currentUser)
        {
            _service = service;
            _pservice = pservice;
            _currentUser = currentUser;
        }

        // GET: Event
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult Past()
        {
            return View();
        }

        [HttpGet]
        public ActionResult SignIn(int id)
        {
            var pin = _currentUser.GetPin();
            var domain = string.Empty;
            var user = _pservice.getUserInfobyPIN(pin);

            if (user == null)
            {
                return View("RedirectInfo");
            }

            if (user.FirstName != null)
            {
                var index = user.FirstName.IndexOf("Contractor");
                if (index != -1) { user.FirstName = user.FirstName.Remove(index); }
            }

            var name = user.FirstName + " " + user.LastName;
            ViewBag.Name = name;
            ViewBag.Pin = pin;
            bool IsOrganizer = false;
            bool allowSignIn = false;
            Person? userOrg = null;
            string? organizers = null;

            EventViewModel evnt;
            Event? evntModel = _service.GetEventByUID(id);
            if (evntModel == null)
            {
                return View("RedirectInfo");
            }

            evnt = EventViewModel.CreateViewModel(evntModel);

            if (_pservice.isAuthenticated(pin, domain))
            {
                IsOrganizer = true;
            }

            if (evnt.Organizers != null)
            {
                foreach (var organizer in evnt.Organizers)
                {
                    if (!IsOrganizer)
                    {
                        IsOrganizer = (pin == organizer);
                    }
                    userOrg = _pservice.getUserInfobyPIN(organizer);
                    if (userOrg != null && userOrg.FirstName != null)
                    {
                        int indexORG = userOrg.FirstName.IndexOf("Contractor");
                        if (indexORG != -1) { userOrg.FirstName = userOrg.FirstName.Remove(indexORG); }
                    }
                    string organizerName = (userOrg?.FirstName ?? "") + " " + (userOrg?.LastName ?? "");
                    organizers += string.Join(", ", organizerName) + ", ";
                }
            }

            if (organizers != null && organizers.Length >= 2)
            {
                organizers = organizers.Substring(0, organizers.Length - 2);
            }

            DateTime checkEndDate = Convert.ToDateTime(evnt.EndDate).AddDays(1);
            if (checkEndDate > DateTime.Now)
            {
                allowSignIn = true;
            }

            ViewBag.allowSignIn = allowSignIn;
            ViewBag.IsOrganizer = IsOrganizer;
            ViewBag.organizers = organizers;

            return View(evnt);
        }

        public ActionResult UpComing()
        {
            return View();
        }

        // GET: Event/Create
        public ActionResult Create()
        {
            var pin = _currentUser.GetPin();
            var user = _pservice.getUserInfobyPIN(pin);

            if (user != null && user.FirstName != null)
            {
                var index = user.FirstName.IndexOf("Contractor");
                if (index != -1) { user.FirstName = user.FirstName.Remove(index); }
            }

            var name = (user?.FirstName ?? "") + " " + (user?.LastName ?? "");
            ViewBag.Name = name;
            ViewBag.Pin = pin;
            return View();
        }

        // POST: Event/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(EventViewModel evnt)
        {
            try
            {
                var pin = _currentUser.GetPin();
                Person? person = _pservice.getUserInfobyPIN(pin);
                evnt.CreatedByPIN = person?.SSA_PIN;
                ModelState.AddModelError("", "You have Successfully create an event");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Sorry, we were unable to create your event");
            }

            return View(evnt);
        }

        [HttpPost]
        public JsonResult addGuest([FromBody] Person person, string evntId)
        {
            string formError = string.Empty;
            try
            {
                if (person != null && person.Id == 0)
                {
                    if (person.Phone != null)
                    {
                        person.Phone = person.Phone.Substring(0, Math.Min(30, person.Phone.Length));
                    }
                    _pservice.Save(person);
                }
            }
            catch (Exception)
            {
                formError = "Cannot add the person";
            }
            return Json(new
            {
                status = string.IsNullOrEmpty(formError) ? "success" : "error",
                message = formError,
                personId = person?.Id ?? 0
            });
        }

        [HttpPost]
        [Route("Event/SignIn")]
        public JsonResult SignIn(string personId, string evntId)
        {
            string formError = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(personId) && !string.IsNullOrEmpty(evntId))
                {
                    int prsnId = Convert.ToInt32(personId);
                    int eventId = Convert.ToInt32(evntId);

                    if ((prsnId > 0) && evntId.All(char.IsNumber))
                    {
                        var evntModel = _service.GetEventByUID(eventId);
                        if (evntModel != null)
                        {
                            EventViewModel evnt = EventViewModel.CreateViewModel(evntModel);
                            if (_service.IsSignedIn(eventId, prsnId))
                            {
                                formError = "User already signed in";
                            }
                            else if (!_service.SignIn(eventId, prsnId))
                            {
                                formError = "Unable to sign in";
                            }
                        }
                        else
                        {
                            formError = "Cannot find the event specified, please try again and make sure you have a valid event";
                        }
                    }
                    else
                    {
                        formError = "Person couldn't be found";
                    }
                }
                else
                {
                    formError = "UserID field cannot be empty";
                }
            }
            catch (Exception)
            {
                formError = "Oops, something went wrong";
            }

            return Json(new
            {
                status = string.IsNullOrEmpty(formError) ? "success" : "error",
                message = formError
            });
        }

        [HttpPost]
        [Route("Event/Register")]
        public JsonResult Register(string personId, string Id)
        {
            string formError = string.Empty;
            var pin = _currentUser.GetPin();
            bool IsOrganizer = false;
            try
            {
                if (!string.IsNullOrEmpty(personId) && !string.IsNullOrEmpty(Id))
                {
                    int prsnId = Convert.ToInt32(personId);
                    int eventId = Convert.ToInt32(Id);

                    if ((prsnId > 0) && Id.All(char.IsNumber))
                    {
                        var evntModel = _service.GetEventByUID(eventId);
                        if (evntModel != null)
                        {
                            EventViewModel evnt = EventViewModel.CreateViewModel(evntModel);
                            if (evnt.Organizers != null)
                            {
                                foreach (var organizerPin in evnt.Organizers)
                                {
                                    if (!IsOrganizer)
                                    {
                                        IsOrganizer = (pin == organizerPin);
                                    }
                                }
                            }

                            if (_service.IsRegister(eventId, prsnId))
                            {
                                formError = "User already Registered";
                            }
                            else
                            {
                                formError = _service.Register(eventId, prsnId, IsOrganizer);
                            }
                        }
                        else
                        {
                            formError = "Cannot find the event specified, please try again and make sure you have a valid event";
                        }
                    }
                    else
                    {
                        formError = "Person couldn't be found";
                    }
                }
                else
                {
                    formError = "UserID field cannot be empty";
                }
            }
            catch (Exception)
            {
                formError = "Oops, something went wrong";
            }

            return Json(new
            {
                status = string.IsNullOrEmpty(formError) ? "success" : "error",
                message = formError
            });
        }

        [Route("Event/Unregister")]
        public JsonResult Unregister(string inputValue, string Id)
        {
            string formError = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(inputValue) && !string.IsNullOrEmpty(Id))
                {
                    Person? person = null;
                    if (inputValue.All(char.IsNumber) && inputValue.Length == 6)
                    {
                        person = _pservice.getUserInfobyPIN(inputValue);
                    }
                    else if (inputValue.ToLower().Contains("@"))
                    {
                        person = _pservice.getUserInfobyEmail(inputValue);
                    }

                    if ((person?.Id > 0) && Id.All(char.IsNumber))
                    {
                        formError = _service.Unregister(Convert.ToInt32(Id), person.Id);
                    }
                    else
                    {
                        formError = "Event or Person couldn't be found";
                    }
                }
            }
            catch (Exception)
            {
                formError = "Exception occured";
            }

            return Json(new
            {
                status = string.IsNullOrEmpty(formError) ? "success" : "error",
                message = formError
            });
        }

        // GET: Event/Edit/5
        public JsonResult Edit([FromBody] EventViewModel evnt)
        {
            var evntId = evnt.Id;
            DateTime startDate = Convert.ToDateTime(evnt.EventStartDate + " " + evnt.EventStartTime);
            DateTime endDate = Convert.ToDateTime(evnt.EventEndDate + " " + evnt.EventEndTime);
            try
            {
                var pin = _currentUser.GetPin();
                var person = _pservice.getUserInfobyPIN(pin);
                var oldEvent = _service.GetEventByUID(evntId);

                if (oldEvent == null)
                {
                    return Json("Error");
                }

                oldEvent.EventName = evnt.EventName ?? oldEvent.EventName;
                foreach (var patt in oldEvent.Patterns)
                {
                    patt.StartDate = startDate;
                    patt.EndDate = endDate;
                    foreach (var sess in patt.Sessions)
                    {
                        sess.StartDate = startDate;
                        sess.EndDate = endDate;
                        sess.Location = evnt.Location;
                    }
                }

                _service.Save(oldEvent);

                return Json("Event Updated");
            }
            catch (Exception)
            {
                return Json("Error");
            }
        }

        // GET: Event/Delete/5
        public JsonResult Delete(int id)
        {
            _service.deleteEvent(id);
            return Json("Success");
        }
    }
}
