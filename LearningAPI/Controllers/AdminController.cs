using AuthApplication.Models;
using AuthApplication.Services;
using LearningAPI.DBContext;
using LearningAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Immutable;
using System.Security.Cryptography.X509Certificates;
using WM.Services;

namespace LearningAPI.Controllers
{
    [ApiController]
    [Route("api/AdminController")]
    public class AdminController : Controller
    {

        private readonly AppDbContext _dbContext;
        private readonly DocumentService _docservice;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public AdminController(AppDbContext dbContext, DocumentService documentService, EmailService emailService, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _docservice = documentService;
            _emailService = emailService;
            _configuration = configuration;

        }


        #region Admin Related APIs

        [HttpGet("GetAllUsersForAdmin")]
        public async Task<IActionResult> GetAllUsersForAdmin()
        {
            try
            {
                var Userdata = await (from u in _dbContext.Users
                                  join r in _dbContext.Roles
                                  on u.RoleID.ToString().ToLower() equals r.RoleID.ToString().ToLower()
                                  where r.RoleName.ToLower() != "Admin"
                                  select new
                                  {
                                      u.UserID,
                                      u.FullName,
                                      u.Email,
                                      RoleName = r.RoleName,
                                      u.InstituteOrBranch,
                                      u.Status,
                                      u.IsActive,
                                      u.CreatedOn,
                                      u.CreatedBy,
                                      u.PicDbPath,
                                      LastLogin = _dbContext.UserLoginHistory
                                                    .Where(lh => lh.UserID == u.UserID)
                                                    .OrderByDescending(lh => lh.LoginTime)
                                                    .Select(lh => lh.LoginTime)
                                                    .FirstOrDefault()
                                  }
                        ).OrderByDescending(x => x.CreatedOn).ToListAsync();
                return Ok(new {success = true, message = "Users data extracted successfully.", data = Userdata});
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message});
            }
        } 

        [HttpGet("GetAllCoursesForAdmin")]
        public async Task<IActionResult> GetAllCoursesForAdmin()
        {
            try
            {
                var Coursedata = await (from c in _dbContext.Course
                                    join u in _dbContext.Users
                                    on c.CreatedBy.ToString().ToLower() equals u.UserID.ToString().ToLower()
                                    select new
                                    {
                                        c.Id,
                                        c.CourseTitle,
                                        c.CategoryOrDepartment,
                                        c.TotalDuration,
                                        c.BasePrice,
                                        c.Status,
                                        c.Mode,
                                        c.IsActive,
                                        c.CreatedOn,
                                        CreatedBy = u.FullName
                                    }
                        ).OrderByDescending(x => x.CreatedOn).ToListAsync();
                return Ok(new { success = true, message = "Courses data extracted successfully.", data = Coursedata });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("GetAllBatchesForAdmin")]
        public async Task<IActionResult> GetAllBatchesForAdmin()
        {
            try
            {
                var BatchData = await _dbContext.Batch
                      .Select(b => new
                      {
                          b.Id,
                          b.CourseId,
                          b.Course,
                          b.BatchName,
                          b.BatchCode,
                          b.PrimaryFacuity,
                          b.Mode,
                          b.StartDate,
                          b.EndDate,
                          b.DaysofWeek,
                          b.StartTime,
                          b.EndTime,
                          b.Status,
                          b.CreatedOn,
                          b.CreatedBy
                      }).OrderByDescending(x => x.CreatedOn).ToListAsync();
                return Ok(new { success = true, message = "Batch data extracted successfully.", data = BatchData });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("GetUserDetailsById")]
        public async Task<IActionResult> GetUserDetailsById(string? UserId)
        {
            try
            {
                if (string.IsNullOrEmpty(UserId))
                {
                    return BadRequest(new { success = false, message = "UserId is required." });
                }
                var userdata = await (from u in _dbContext.Users
                                      join r in _dbContext.Roles
                                      on u.RoleID.ToString().ToLower() equals r.RoleID.ToString().ToLower()
                                      where u.UserID.ToString().ToLower() == UserId.ToString().ToLower()
                                      select new
                                      {
                                          u.UserID,
                                          u.RoleID,
                                          u.UserName,
                                          u.FullName,
                                          u.RoleName,
                                          u.Email,
                                          u.PhoneNumber,
                                          u.ClientId,
                                          u.InstituteOrBranch,
                                          u.IsActive,
                                          u.Status,
                                          u.EmailStatus,
                                          u.CreatedOn,
                                          u.CreatedBy,
                                          u.ModifiedOn,
                                          u.ModifiedBy,
                                          u.PicDbPath,
                                      }).FirstOrDefaultAsync();

                if (userdata == null)
                {
                    return NotFound(new { success = false, message = "User not found." });
                }

                return Ok(new { success = true, message = "Users data extracted successfully.", data = userdata });

            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }

        }

        [HttpPost("SendPaymentReminder")]
        public async Task<IActionResult> SendPaymentReminder([FromBody] SendPaymentReminderRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.UserName))
            {
                return BadRequest("Invalid request data.");
            }

            var result = await _emailService.SendPaymentReminderMail(
                request.Email,
                request.UserName,
                request.Message
            );

            if (!result)
                return StatusCode(500, "Failed to send payment reminder email.");

            string userNotificationDesc = $"Admin has sent you a payment reminder. Please check your email ({request.Email}) for details.";
            string adminNotificationDesc = $"You have successfully sent a payment reminder to {request.UserName} ({request.Email}).";

            // Log admin activity
            var adminActivityLog = new UserActivityLog
            {
                SNType = "Message Sent",
                SNTital = "Payment Reminder",
                SNDescription = adminNotificationDesc,
                SNActionUserId = request.SenderUserId,
                SNDate = DateTime.Now,
                IsActive = true,
                IsRead = false,
                CreatedOn = DateTime.Now,
                CreatedBy = request.SenderUserId
            };
            _dbContext.UserActivityLog.Add(adminActivityLog);

            // Log user notification
            var userActivityLog = new UserActivityLog
            {
                SNType = "New Message",
                SNTital = "Payment Reminder",
                SNDescription = userNotificationDesc,
                SNActionUserId = request.SenderUserId,
                SNReviewUserId = request.ReceiverUserId,
                SNDate = DateTime.Now,
                IsActive = true,
                IsRead = false,
                CreatedOn = DateTime.Now,
                CreatedBy = request.SenderUserId
            };
            _dbContext.UserActivityLog.Add(userActivityLog);

            await _dbContext.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Payment reminder email sent successfully."
            });
        }

        [HttpPost("SendMessageFromAdmin")]
        public async Task<IActionResult> SendMessageFromAdmin([FromBody] SendMesageToEmail request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.UserName))
            {
                return BadRequest("Invalid request data.");
            }

            var emailSent = await _emailService.SendAdminMessageEmail(
                request.Email,
                request.UserName,
                request.Message,
                request.Subject
            );

            if (!emailSent)
                return StatusCode(500, "Failed to send message email.");

            string adminNotificationDesc = $"Message sent to user '{request.UserName}'.";
            string userNotificationDesc = $"You have received a new message from the admin to '{request.Email}'. Please check your inbox for details.";

            var adminActivityLog = new UserActivityLog
            {
                SNType = "Message Sent",
                SNTital = "Message to User",
                SNDescription = adminNotificationDesc,
                SNActionUserId = request.SenderUserId,
                SNReviewUserId = request.ReceiverUserId,
                SNDate = DateTime.Now,
                IsActive = true,
                IsRead = false,
                CreatedOn = DateTime.Now,
                CreatedBy = request.SenderUserId
            };
            _dbContext.UserActivityLog.Add(adminActivityLog);

            var userActivityLog = new UserActivityLog
            {
                SNType = "Message Received",
                SNTital = "Message from Admin",
                SNDescription = userNotificationDesc,
                SNActionUserId = request.SenderUserId,
                SNReviewUserId = request.ReceiverUserId,
                SNDate = DateTime.Now,
                IsActive = true,
                IsRead = false,
                CreatedOn = DateTime.Now,
                CreatedBy = request.SenderUserId
            };
            _dbContext.UserActivityLog.Add(userActivityLog);
            await _dbContext.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Message sent successfully and notifications logged."
            });
        }

    }

    #endregion

}
