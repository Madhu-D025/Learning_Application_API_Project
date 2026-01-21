using AuthApplication.Models;
using AuthApplication.Services;
using DMSAPI.Services;
using LearningAPI.DBContext;
using LearningAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WM.Services;

namespace LearningAPI.Controllers
{
    [ApiController]
    [Route("api/CourseController")]
    public class CourseController : Controller
    {
        private readonly AppDbContext _dbContext;
        private readonly DocumentService _docservice;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public CourseController(AppDbContext dbContext, DocumentService documentService, EmailService emailService, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _docservice = documentService;
            _emailService = emailService;
            _configuration = configuration;

        }


        #region Course Related APIs

        [HttpPost("CreateCourse")]
        public async Task<IActionResult> CreateCourse([FromForm] CourseDto data)
        {
            var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                if (string.IsNullOrWhiteSpace(data.CourseTitle))
                    return Ok(new { success = false, message = "CourseTitle is required." });

                if (string.IsNullOrWhiteSpace(data.UserId))
                    return Ok(new { success = false, message = "UserId is required." });

                var existingCourseTitle = _dbContext.Course.FirstOrDefault(tb1 => tb1.CourseTitle.ToLower().Trim() == data.CourseTitle.ToLower().Trim());
                if (existingCourseTitle != null)
                {
                    return Ok(new { success = false, message = "Course Title is already exist please enter the another Course Title." });
                }
                
                if (data.BasePrice < 0 || data.DiscountedPrice < 0)
                {
                    return Ok(new { success = false, message = "Price values cannot be negative." });
                }

                if (data.DiscountedPrice > data.BasePrice)
                {
                    return Ok(new { success = false, message = "DiscountedPrice cannot be greater than BasePrice." });
                }
                    

                // Instructor Profile related logic
                string filePath = null;
                string dbFilePath = null;
                if (data.ProfilePic != null)
                {
                    string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    string folderName = "CourseProfileAttachments";
                    string portalAddressLink = _configuration["ApiURL"];
                    string fullFolderPath = System.IO.Path.Combine(folderPath, folderName);
                    if (!Directory.Exists(fullFolderPath))
                        Directory.CreateDirectory(fullFolderPath);
                    var fileName = $"{Guid.NewGuid()}_{data.ProfilePic.FileName.Replace(" ", "_")}";
                    filePath = System.IO.Path.Combine(fullFolderPath, fileName);
                    dbFilePath = System.IO.Path.Combine(portalAddressLink, folderName, fileName).Replace("\\", "/");
                    if (!Directory.Exists(fullFolderPath))
                    {
                        Directory.CreateDirectory(fullFolderPath);
                    }
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await data.ProfilePic.CopyToAsync(stream);
                    }
                }
                var newCourse = new Course
                {
                    CourseTitle = data.CourseTitle,
                    SubtitleOrTagline = data.SubtitleOrTagline,
                    CategoryOrDepartment = data.CategoryOrDepartment,
                    Badge = data.Badge,
                    Language = data.Language,
                    LastUpdatedDate = data.LastUpdatedDate,
                    LearningOutcomes = data.LearningOutcomes,
                    CourseDescription = data.CourseDescription,
                    BasePrice = data.BasePrice,
                    Currency = data.Currency,
                    DiscountedPrice = data.DiscountedPrice,
                    ProjectsCount = data.ProjectsCount,
                    ResourcesCount = data.ResourcesCount,
                    LifeTimeAccess = data.LifeTimeAccess,
                    IssueCertificates = data.IssueCertificates,
                    InstructorName = data.InstructorName,
                    InstructorTitle = data.InstructorTitle,
                    ShortBio = data.ShortBio,
                    Level = data.Level,
                    Mode = data.Mode,
                    Prerequisites = data.Prerequisites,
                    TargetAudience = data.TargetAudience,
                    TotalDuration = data.TotalDuration,
                    IsActive = data.IsActive,
                    Status = data.Status,
                    CertificateTemplate = data.CertificateTemplate,
                    MinimumCompletion = data.MinimumCompletion,
                    MinimumPassingScore = data.MinimumPassingScore,
                    MinimumAttendance = data.MinimumAttendance,
                    AllDuesCleared = data.AllDuesCleared,
                    EnableQRVerification = data.EnableQRVerification,
                    AllowStudentsToDownloadPDF = data.AllowStudentsToDownloadPDF,
                    SendCerificateViaEmailOnIssue = data.SendCerificateViaEmailOnIssue,
                    CreatedBy = data.UserId,
                    CreatedOn = DateTime.Now,
                    InstructorProfilePath = filePath,
                    InstructorPicDbPath = dbFilePath
                };

                await _dbContext.Course.AddAsync(newCourse);
                await _dbContext.SaveChangesAsync();
                int CourseId = newCourse.Id;

                // Thumbnail/BannerImage related Document related logic
                if (data.Documents != null && data.Documents.Any())
                {
                    var documentDto = new Documentdto
                    {
                        Documents = data.Documents,
                        DocumentId = CourseId.ToString(),
                        documentType = "CourseAttachments",
                        FolderName = "CourseAttachments",
                        UserID = data.UserId
                    };

                    await _docservice.DocumentsUpload(documentDto);
                }

                // To Save Curriculum records related logic
                if (data.Curriculum != null && data.Curriculum.Count > 0)
                {
                    var curriculumList = data.Curriculum.Select(curriculumdto => new Curriculum
                    {
                        CourseId = CourseId,
                        SectionTitle = curriculumdto.SectionTitle,
                        Description = curriculumdto.Description,
                        CreatedBy = data.UserId,
                        CreatedOn = DateTime.Now
                    }).ToList();

                    await _dbContext.Curriculum.AddRangeAsync(curriculumList);
                    await _dbContext.SaveChangesAsync();
                }

                Log.DataLog($"{data.UserId}",$"Course Id {newCourse.Id} created with name {newCourse.CourseTitle} by {data.UserId}","Course");

                // Activity Creation related logic
                var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserID.ToString().ToLower() == data.UserId.ToString().ToLower());
                var createdByName = user?.FullName ?? "Unknown User";
                var userActivityLog = new UserActivityLog
                {
                    SNType = "Course Creation",
                    SNTital = "Course Created",
                    SNDescription = $"Course '{data.CourseTitle}' was successfully created by user '{createdByName}'.",
                    SNActionUserId = data.UserId,
                    CreatedOn = DateTime.Now,
                    IsActive = true,
                    IsRead = false
                };
                _dbContext.UserActivityLog.Add(userActivityLog);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                return Ok(new { success = true, message = "Course created successfully.", data = new { CourseId = newCourse.Id } });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("UpdateCourse")]
        public async Task<IActionResult> UpdateCourse([FromForm] CourseDto data)
        {
            var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                if (data == null)
                    return Ok(new { success = false, message = "Invalid request data." });

                if (data.Id <= 0 || data.Id == null)
                    return Ok(new { success = false, message = "CourseId is required for update." });

                if (string.IsNullOrWhiteSpace(data.UserId))
                    return Ok(new { success = false, message = "UserId is required." });

                var existingCourse = await _dbContext.Course.FirstOrDefaultAsync(x => x.Id == data.Id);
                if (existingCourse == null)
                    return Ok(new { success = false, message = $"CourseId {data.Id} not found." });

                if (!string.IsNullOrWhiteSpace(data.CourseTitle))
                {
                    bool isDuplicateTitle = await _dbContext.Course
                        .AnyAsync(c => c.CourseTitle.ToLower().Trim() == data.CourseTitle.ToLower().Trim() && c.Id != data.Id);

                    if (isDuplicateTitle)
                    {
                        return Ok(new { success = false, message = $"CourseTitle '{data.CourseTitle}' already exists." });
                    }
                }

                if (data.BasePrice < 0 || data.DiscountedPrice < 0)
                {
                    return Ok(new { success = false, message = "Price values cannot be negative." });
                }
                    

                if (data.DiscountedPrice > data.BasePrice)
                {
                    return Ok(new { success = false, message = "DiscountedPrice cannot exceed BasePrice." });
                }
                    

                int courseId = existingCourse.Id;
                List<string> updatedFields = new List<string>();

                void UpdateField<T>(string fieldName, T existingValue, T newValue, Action<T> updateAction)
                {
                    if (!EqualityComparer<T>.Default.Equals(existingValue, newValue))
                    {
                        updateAction(newValue);
                        updatedFields.Add($"{fieldName}: Existing Data : \"{existingValue}\" Updated to \"{newValue}\"");
                    }
                }

                UpdateField("CourseTitle", existingCourse.CourseTitle, data.CourseTitle, v => existingCourse.CourseTitle = v);
                UpdateField("SubtitleOrTagline", existingCourse.SubtitleOrTagline, data.SubtitleOrTagline, v => existingCourse.SubtitleOrTagline = v);
                UpdateField("CategoryOrDepartment", existingCourse.CategoryOrDepartment, data.CategoryOrDepartment, v => existingCourse.CategoryOrDepartment = v);
                UpdateField("Badge", existingCourse.Badge, data.Badge, v => existingCourse.Badge = v);
                UpdateField("Language", existingCourse.Language, data.Language, v => existingCourse.Language = v);
                UpdateField("LastUpdatedDate", existingCourse.LastUpdatedDate, data.LastUpdatedDate, v => existingCourse.LastUpdatedDate = v);
                UpdateField("LearningOutcomes", existingCourse.LearningOutcomes, data.LearningOutcomes, v => existingCourse.LearningOutcomes = v);
                UpdateField("CourseDescription", existingCourse.CourseDescription, data.CourseDescription, v => existingCourse.CourseDescription = v);
                UpdateField("BasePrice", existingCourse.BasePrice, data.BasePrice, v => existingCourse.BasePrice = v);
                UpdateField("Currency", existingCourse.Currency, data.Currency, v => existingCourse.Currency = v);
                UpdateField("DiscountedPrice", existingCourse.DiscountedPrice, data.DiscountedPrice, v => existingCourse.DiscountedPrice = v);
                UpdateField("ProjectsCount", existingCourse.ProjectsCount, data.ProjectsCount, v => existingCourse.ProjectsCount = v);
                UpdateField("ResourcesCount", existingCourse.ResourcesCount, data.ResourcesCount, v => existingCourse.ResourcesCount = v);
                UpdateField("LifeTimeAccess", existingCourse.LifeTimeAccess, data.LifeTimeAccess, v => existingCourse.LifeTimeAccess = v);
                UpdateField("IssueCertificates", existingCourse.IssueCertificates, data.IssueCertificates, v => existingCourse.IssueCertificates = v);
                UpdateField("InstructorName", existingCourse.InstructorName, data.InstructorName, v => existingCourse.InstructorName = v);
                UpdateField("InstructorTitle", existingCourse.InstructorTitle, data.InstructorTitle, v => existingCourse.InstructorTitle = v);
                UpdateField("ShortBio", existingCourse.ShortBio, data.ShortBio, v => existingCourse.ShortBio = v);
                UpdateField("Level", existingCourse.Level, data.Level, v => existingCourse.Level = v);
                UpdateField("Mode", existingCourse.Mode, data.Mode, v => existingCourse.Mode = v);
                UpdateField("Prerequisites", existingCourse.Prerequisites, data.Prerequisites, v => existingCourse.Prerequisites = v);
                UpdateField("TargetAudience", existingCourse.TargetAudience, data.TargetAudience, v => existingCourse.TargetAudience = v);
                UpdateField("TotalDuration", existingCourse.TotalDuration, data.TotalDuration, v => existingCourse.TotalDuration = v);
                UpdateField("CertificateTemplate", existingCourse.CertificateTemplate, data.CertificateTemplate, v => existingCourse.CertificateTemplate = v);
                UpdateField("MinimumCompletion", existingCourse.MinimumCompletion, data.MinimumCompletion, v => existingCourse.MinimumCompletion = v);
                UpdateField("MinimumPassingScore", existingCourse.MinimumPassingScore, data.MinimumPassingScore, v => existingCourse.MinimumPassingScore = v);
                UpdateField("MinimumAttendance", existingCourse.MinimumAttendance, data.MinimumAttendance, v => existingCourse.MinimumAttendance = v);
                UpdateField("AllDuesCleared", existingCourse.AllDuesCleared, data.AllDuesCleared, v => existingCourse.AllDuesCleared = v);
                UpdateField("EnableQRVerification", existingCourse.EnableQRVerification, data.EnableQRVerification, v => existingCourse.EnableQRVerification = v);
                UpdateField("AllowStudentsToDownloadPDF", existingCourse.AllowStudentsToDownloadPDF, data.AllowStudentsToDownloadPDF, v => existingCourse.AllowStudentsToDownloadPDF = v);
                UpdateField("SendCerificateViaEmailOnIssue", existingCourse.SendCerificateViaEmailOnIssue, data.SendCerificateViaEmailOnIssue, v => existingCourse.SendCerificateViaEmailOnIssue = v);
                UpdateField("IsActive", existingCourse.IsActive, data.IsActive, v => existingCourse.IsActive = v);
                UpdateField("Status", existingCourse.Status, data.Status, v => existingCourse.Status = v);
                existingCourse.ModifiedBy = data.UserId;
                existingCourse.ModifiedOn = DateTime.Now;

                // Instructor Profile Image Upload (Remove Previous Instructor Profile Path & update the new one)
                if (data.ProfilePic != null)
                {
                    if (!string.IsNullOrEmpty(existingCourse.InstructorPicDbPath) && System.IO.File.Exists(existingCourse.InstructorProfilePath))
                    {
                        System.IO.File.Delete(existingCourse.InstructorProfilePath);
                    }

                    string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    string folderName = "CourseProfileAttachments";
                    string portalAddressLink = _configuration["ApiURL"];
                    string fullFolderPath = System.IO.Path.Combine(folderPath, folderName);
                    if (!Directory.Exists(fullFolderPath))
                        Directory.CreateDirectory(fullFolderPath);
                    var fileName = $"{Guid.NewGuid()}_{data.ProfilePic.FileName.Replace(" ", "_")}";
                    var newFilePath = System.IO.Path.Combine(fullFolderPath, fileName);
                    var newDbFilePath = System.IO.Path.Combine(portalAddressLink, folderName, fileName).Replace("\\", "/");
                    using (var stream = new FileStream(newFilePath, FileMode.Create))
                    {
                        await data.ProfilePic.CopyToAsync(stream);
                    }
                    existingCourse.InstructorProfilePath = newFilePath;
                    existingCourse.InstructorPicDbPath = newDbFilePath;
                    updatedFields.Add($"ProfilePic: Updated to \"{newDbFilePath}\"");
                }
                existingCourse.ModifiedBy = data.UserId;
                existingCourse.ModifiedOn = DateTime.Now;
                _dbContext.Course.Update(existingCourse);

                // Thumbnail/Banner Image Document Upload (Remove the prevoius document and update the new one)
                if (data.Documents != null && data.Documents.Any())
                {
                    var oldAttachments = _dbContext.DocumentMaster
                        .Where(a => a.DocumentId == existingCourse.Id.ToString()
                                 && a.DocumentType == "CourseAttachments");

                    _dbContext.DocumentMaster.RemoveRange(oldAttachments);

                    var documentDto = new Documentdto
                    {
                        Id = existingCourse.Id.ToString(),
                        Documents = data.Documents,
                        DocumentId = existingCourse.Id.ToString(),
                        documentType = "CourseAttachments",
                        FolderName = "CourseAttachments",
                        UserID = data.UserId
                    };

                    await _docservice.DocumentsUpload(documentDto);
                }

                // Remove the existing Curriculum related records(based on the CourseId) and update with the new records
                var oldCurriculum = _dbContext.Curriculum.Where(x => x.CourseId == existingCourse.Id);
                _dbContext.Curriculum.RemoveRange(oldCurriculum);
                if (data.Curriculum != null && data.Curriculum.Any())
                {
                    var curriculumEntities = data.Curriculum.Select(x => new Curriculum
                    {
                        CourseId = existingCourse.Id,
                        SectionTitle = x.SectionTitle,
                        Description = x.Description,
                        CreatedBy = data.UserId,
                        CreatedOn = DateTime.Now
                    }).ToList();
                    await _dbContext.Curriculum.AddRangeAsync(curriculumEntities);
                }
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserID.ToString().ToLower() == data.UserId.ToString().ToLower());
                var userName = user?.FullName ?? "Unknown User";

                // Activity Updation related logic
                var userActivityLog = new UserActivityLog
                {
                    SNType = "Course Updation",
                    SNTital = "Course Updated",
                    SNDescription = $"Course '{data.CourseTitle}' was successfully updated by user '{userName}'.",
                    SNActionUserId = data.UserId,
                    CreatedOn = DateTime.Now,
                    IsActive = true,
                    IsRead = false
                };
                _dbContext.UserActivityLog.Add(userActivityLog);
                await _dbContext.SaveChangesAsync();

                if (updatedFields.Any())
                {
                    Log.DataLog($"{data.UserId}", $"Course Id {courseId} updated fields: {string.Join(", ", updatedFields)}","Course");
                }
                return Ok(new { success = true, message = "Course updated successfully.", data });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("GetAllCourses")]
        public async Task<IActionResult> GetAllCourses()
        {
            try
            {
                var courses = await _dbContext.Course
                    .Select(c => new
                    {
                        c.Id,
                        c.CourseTitle,
                        c.SubtitleOrTagline,
                        c.CategoryOrDepartment,
                        c.Badge,
                        c.Language,
                        c.LastUpdatedDate,
                        c.LearningOutcomes,
                        c.CourseDescription,
                        c.BasePrice,
                        c.Currency,
                        c.DiscountedPrice,
                        c.ProjectsCount,
                        c.ResourcesCount,
                        c.LifeTimeAccess,
                        c.IssueCertificates,
                        c.InstructorName,
                        c.InstructorTitle,
                        c.ShortBio,
                        c.InstructorPicDbPath,
                        c.Level,
                        c.Mode,
                        c.Prerequisites,
                        c.TargetAudience,
                        c.TotalDuration,
                        c.IsActive,
                        c.Status,
                        c.CertificateTemplate,
                        c.MinimumCompletion,
                        c.MinimumPassingScore,
                        c.MinimumAttendance,
                        c.AllDuesCleared,
                        c.EnableQRVerification,
                        c.AllowStudentsToDownloadPDF,
                        c.SendCerificateViaEmailOnIssue,
                        c.CreatedOn,
                        c.CreatedBy,
                        c.ModifiedBy,
                        c.ModifiedOn,
                        curriculumList = _dbContext.Curriculum
                                            .Where(cur => cur.CourseId == c.Id)
                                            .Select(cur => new
                                            {
                                                cur.Id,
                                                cur.SectionTitle,
                                                cur.Description
                                            }).ToList(),
                        Documents = _dbContext.DocumentMaster
                                .Where(d => d.DocumentId.ToString() == c.Id.ToString() && d.DocumentType == "CourseAttachments")
                                .Select(d => new
                                {
                                    d.Id,
                                    d.DocumentId,
                                    d.DocumentType,
                                    d.DocumentExtention,
                                    d.DocumentURL
                                }).ToList()
                    }).OrderByDescending(x => x.CreatedOn).ToListAsync();
                return Ok(new { success = true, message = "Course data fetched successfully.", data = courses });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }


        }

        [HttpGet("GetCourseById")]
        public async Task<IActionResult> GetCourseById(int courseId)
        {
            try
            {
                if(courseId <= 0 || courseId == null)
                {
                    return Ok(new { success = false, message = "CourseId is required." });
                }
                var checkcourse = await _dbContext.Course.FirstOrDefaultAsync(x => x.Id == courseId);
                if(checkcourse == null)
                {
                    return Ok(new { success = false, message = $"CourseId {courseId} not found." });
                }
                var course = await (from c in _dbContext.Course
                              where c.Id == courseId
                              select new
                              {
                                  c.Id,
                                  c.CourseTitle,
                                  c.SubtitleOrTagline,
                                  c.CategoryOrDepartment,
                                  c.Badge,
                                  c.Language,
                                  c.LastUpdatedDate,
                                  c.LearningOutcomes,
                                  c.CourseDescription,
                                  c.BasePrice,
                                  c.Currency,
                                  c.DiscountedPrice,
                                  c.ProjectsCount,
                                  c.ResourcesCount,
                                  c.LifeTimeAccess,
                                  c.IssueCertificates,
                                  c.InstructorName,
                                  c.InstructorTitle,
                                  c.ShortBio,
                                  c.InstructorPicDbPath,
                                  c.Level,
                                  c.Mode,
                                  c.Prerequisites,
                                  c.TargetAudience,
                                  c.TotalDuration,
                                  c.IsActive,
                                  c.Status,
                                  c.CertificateTemplate,
                                  c.MinimumCompletion,
                                  c.MinimumPassingScore,
                                  c.MinimumAttendance,
                                  c.AllDuesCleared,
                                  c.EnableQRVerification,
                                  c.AllowStudentsToDownloadPDF,
                                  c.SendCerificateViaEmailOnIssue,
                                  c.CreatedOn,
                                  c.CreatedBy,
                                  c.ModifiedBy,
                                  c.ModifiedOn,
                                  Curriculum = _dbContext.Curriculum
                                                .Where(cur => cur.CourseId == c.Id)
                                                .Select(cur => new
                                                {
                                                    cur.Id,
                                                    cur.SectionTitle,
                                                    cur.Description
                                                }).ToList(),
                                  Documents = _dbContext.DocumentMaster
                                                .Where(d => d.DocumentId.ToString() == c.Id.ToString() && d.DocumentType == "CourseAttachments")
                                                .Select(d => new
                                                {
                                                    d.Id,
                                                    d.DocumentId,
                                                    d.DocumentType,
                                                    d.DocumentExtention,
                                                    d.DocumentURL
                                                }).ToList()
                              }).FirstOrDefaultAsync();
                if (course == null)
                {
                    return Ok(new { success = false, message = $"CourseId {courseId} not found." });
                }
                return Ok(new { success = true,message = "Course data fetched successfully.", data = course });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("DeleteCourseById")]
        public async Task<IActionResult> DeleteCourseById(int courseId, string? userId)
        {
            try
            {
                if (courseId <= 0)
                    return Ok(new { success = false, message = "Invalid Course Id." });
                if (string.IsNullOrEmpty(userId))
                    return Ok(new { success = false, message = "UserId is required." });
                var userExists = await _dbContext.Users
                    .AnyAsync(u => u.UserID.ToString().ToLower() == userId.ToLower());
                if (!userExists)
                    return Ok(new { success = false, message = "UserId not found." });
                var course = await _dbContext.Course
                    .FirstOrDefaultAsync(c => c.Id == courseId);
                if (course == null)
                    return Ok(new { success = false, message = "Course not found." });
                var transaction = await _dbContext.Database.BeginTransactionAsync();
                try
                {
                    var curriculumList = await _dbContext.Curriculum
                        .Where(c => c.CourseId == courseId)
                        .ToListAsync();
                    if (curriculumList.Any())
                    {
                        _dbContext.Curriculum.RemoveRange(curriculumList);
                    }

                    var documentlist = await _dbContext.DocumentMaster
                        .Where(d => d.DocumentId.ToString() == courseId.ToString()).ToListAsync();
                    if(documentlist.Any())
                    {
                        _dbContext.DocumentMaster.RemoveRange(documentlist);
                    }
                    _dbContext.Course.Remove(course);
                    await _dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();
                    Log.DataLog(userId, $"Course Id {courseId} with title '{course.CourseTitle}' and its curriculum deleted successfully by {userId}", "Course");
                    var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserID.ToString().ToLower() == userId.ToLower());
                    var userName = user?.FullName ?? "Unknown User";
                    var userActivityLog = new UserActivityLog
                    {
                        SNType = "Course Deletion",
                        SNTital = "Course Deleted",
                        SNDescription = $"Course '{course.CourseTitle}' was successfully deleted by user '{userName}'.",
                        SNActionUserId = userId,
                        CreatedOn = DateTime.Now,
                        IsActive = true,
                        IsRead = false
                    };
                    _dbContext.UserActivityLog.Add(userActivityLog);
                    await _dbContext.SaveChangesAsync();
                    return Ok(new { success = true, message = "Course deleted successfully." });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return Ok(new { success = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }


        #endregion
    }

}
