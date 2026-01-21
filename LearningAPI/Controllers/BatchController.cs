using AuthApplication.Services;
using DMSAPI.Services;
using LearningAPI.DBContext;
using LearningAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;
using WM.Services;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace LearningAPI.Controllers
{
    [ApiController]
    [Route("api/BatchController")]
    public class BatchController : Controller
    {
        private readonly AppDbContext _dbContext;
        private readonly DocumentService _docservice;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public BatchController(AppDbContext dbContext, DocumentService documentService, EmailService emailService, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _docservice = documentService;
            _emailService = emailService;
            _configuration = configuration;

        }


        #region Batch Related APIs

        [HttpPost("CreateOrUpdateBatch")]
        public async Task<IActionResult> CreateOrUpdateBatch(BatchDto data)
        {
            var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var existingBatch = await _dbContext.Batch
                    .FirstOrDefaultAsync(x => x.Id == data.Id);

                int id = 0;

                // Update existing batch
                if (existingBatch != null)
                {
                    var duplicateBatch = await _dbContext.Batch.AnyAsync(x =>
                                                            x.Id != data.Id &&
                                                            x.Course.ToLower() == data.Course.ToLower() &&
                                                            x.BatchName.ToLower() == data.BatchName.ToLower() &&
                                                            x.BatchCode.ToLower() == data.BatchCode.ToLower());

                    if (duplicateBatch)
                    {
                        return Ok(new
                        {
                            success = false,
                            message = "A batch with the same Course, Batch Name, and Batch Code already exists."
                        });
                    }

                    TimeSpan newStartTime, newEndTime;
                    bool TryParseTime(string timeString, out TimeSpan time)
                    {
                        time = TimeSpan.Zero;
                        if (string.IsNullOrWhiteSpace(timeString)) return false;
                        timeString = timeString.Trim();

                        if (TimeSpan.TryParse(timeString, out time)) return true;

                        if (DateTime.TryParseExact(timeString, "hh:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                        {
                            time = dt.TimeOfDay;
                            return true;
                        }
                        return false;
                    }

                    if (!TryParseTime(data.StartTime, out newStartTime))
                        return Ok(new { success = false, message = "Invalid StartTime format. Use 'HH:mm' or 'hh:mm AM/PM'." });

                    if (!TryParseTime(data.EndTime, out newEndTime))
                        return Ok(new { success = false, message = "Invalid EndTime format. Use 'HH:mm' or 'hh:mm AM/PM'." });

                    if (newStartTime >= newEndTime)
                        return Ok(new { success = false, message = "StartTime must be before EndTime." });

                    var overlappingBatches = await _dbContext.Batch
                        .Where(x => x.PrimaryFacuity.ToLower() == data.PrimaryFacuity.ToLower()
                                    && x.IsActive == true
                                    && x.Id != data.Id
                                    && x.StartDate <= data.EndDate
                                    && x.EndDate >= data.StartDate)
                        .ToListAsync();

                    foreach (var batch in overlappingBatches)
                    {
                        if (TryParseTime(batch.StartTime, out TimeSpan existingStart) &&
                            TryParseTime(batch.EndTime, out TimeSpan existingEnd))
                        {
                            if (newStartTime < existingEnd && newEndTime > existingStart)
                            {
                                return Ok(new
                                {
                                    success = false,
                                    message = $"PrimaryFaculty '{data.PrimaryFacuity}' already has a batch '{batch.BatchName}' scheduled between {batch.StartDate:yyyy-MM-dd} {batch.StartTime} - {batch.EndTime}."
                                });
                            }
                        }
                    }


                    id = existingBatch.Id;
                    List<string> updatedFields = new List<string>();

                    void UpdateField<T>(string fieldName, T existingValue, T newValue, Action<T> applyChange)
                    {
                        if (!EqualityComparer<T>.Default.Equals(existingValue, newValue))
                        {
                            applyChange(newValue);
                            updatedFields.Add($"{fieldName}: Existing Data : \"{existingValue}\" Updated to \"{newValue}\"");
                        }
                    }
                    UpdateField("CourseId", existingBatch.CourseId, data.CourseId, val => existingBatch.CourseId = val);
                    UpdateField("Course", existingBatch.Course, data.Course, val => existingBatch.Course = val);
                    UpdateField("BatchName", existingBatch.BatchName, data.BatchName, val => existingBatch.BatchName = val);
                    UpdateField("BatchCode", existingBatch.BatchCode, data.BatchCode, val => existingBatch.BatchCode = val);
                    UpdateField("Mode", existingBatch.Mode, data.Mode, val => existingBatch.Mode = val);
                    UpdateField("BranchOrCampus", existingBatch.BranchOrCampus, data.BranchOrCampus, val => existingBatch.BranchOrCampus = val);
                    UpdateField("PrimaryFacuity", existingBatch.PrimaryFacuity, data.PrimaryFacuity, val => existingBatch.PrimaryFacuity = val);
                    UpdateField("NotesToFaculty", existingBatch.NotesToFaculty, data.NotesToFaculty, val => existingBatch.NotesToFaculty = val);
                    UpdateField("StartDate", existingBatch.StartDate, data.StartDate, val => existingBatch.StartDate = val);
                    UpdateField("EndDate", existingBatch.EndDate, data.EndDate, val => existingBatch.EndDate = val);
                    UpdateField("DaysofWeek", existingBatch.DaysofWeek, data.DaysofWeek, val => existingBatch.DaysofWeek = val);
                    UpdateField("StartTime", existingBatch.StartTime, data.StartTime, val => existingBatch.StartTime = val);
                    UpdateField("EndTime", existingBatch.EndTime, data.EndTime, val => existingBatch.EndTime = val);
                    UpdateField("Location", existingBatch.Location, data.Location, val => existingBatch.Location = val);
                    UpdateField("SeatCapacity", existingBatch.SeatCapacity, data.SeatCapacity, val => existingBatch.SeatCapacity = val);
                    UpdateField("WaitlistCapacity", existingBatch.WaitlistCapacity, data.WaitlistCapacity, val => existingBatch.WaitlistCapacity = val);
                    UpdateField("Status", existingBatch.Status, data.Status, val => existingBatch.Status = val);
                    UpdateField("ShowBatchToStudent", existingBatch.ShowBatchToStudent, data.ShowBatchToStudent, val => existingBatch.ShowBatchToStudent = val);
                    UpdateField("IsActive", existingBatch.IsActive, data.IsActive, val => existingBatch.IsActive = val);
                    existingBatch.ModifiedBy = data.UserId;
                    existingBatch.ModifiedOn = DateTime.Now;
                    _dbContext.Batch.Update(existingBatch);
                    await _dbContext.SaveChangesAsync();
                    Log.DataLog($"{data.UserId}",$"Batch {id} updated fields: {string.Join(", ", updatedFields)} by {data.UserId} ", "Batch");
                    var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserID.ToString().ToLower() == data.UserId.ToString().ToLower());
                    var createdByName = user?.FullName ?? "Unknown User";
                    var userActivityLog = new UserActivityLog
                    {
                        SNType = "Batch Updation",
                        SNTital = "Batch Updated",
                        SNDescription = $"Course '{data.Course}' with batch '{data.BatchName}' was Updated successfully by {createdByName}.",
                        SNActionUserId = data.UserId,
                        CreatedOn = DateTime.Now,
                        IsActive = true,
                        IsRead = false
                    };
                    _dbContext.UserActivityLog.Add(userActivityLog);
                    await _dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok(new { success = true, message = "Batch data updated successfully.", data = data });
                }

                // Create new batch
                else
                {

                    var BatchCheck = await _dbContext.Batch
                        .Where(x => x.Course.ToLower().Trim() == data.Course.ToLower().Trim() && x.BatchName.ToLower().Trim() == data.BatchName.ToLower().Trim() && x.BatchCode.ToLower().Trim() == data.BatchCode.ToLower().Trim()).FirstOrDefaultAsync();

                    if (BatchCheck != null)
                    {
                        return Ok(new { success = false, message = $"Course with the same Batch Name are already exist" });
                    }


                    TimeSpan newStartTime, newEndTime;
                    bool TryParseTime(string timeString, out TimeSpan time)
                    {
                        time = TimeSpan.Zero;
                        if (string.IsNullOrWhiteSpace(timeString)) return false;
                        timeString = timeString.Trim();

                        if (TimeSpan.TryParse(timeString, out time)) return true;

                        if (DateTime.TryParseExact(timeString, "hh:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                        {
                            time = dt.TimeOfDay;
                            return true;
                        }
                        return false;
                    }

                    if (!TryParseTime(data.StartTime, out newStartTime))
                        return Ok(new { success = false, message = "Invalid StartTime format. Use 'HH:mm' or 'hh:mm AM/PM'." });

                    if (!TryParseTime(data.EndTime, out newEndTime))
                        return Ok(new { success = false, message = "Invalid EndTime format. Use 'HH:mm' or 'hh:mm AM/PM'." });

                    if (newStartTime >= newEndTime)
                        return Ok(new { success = false, message = "StartTime must be before EndTime." });

                    var overlappingBatches = await _dbContext.Batch
                        .Where(x => x.PrimaryFacuity.ToLower() == data.PrimaryFacuity.ToLower()
                                    && x.IsActive == true
                                    && x.Id != data.Id
                                    && x.StartDate <= data.EndDate
                                    && x.EndDate >= data.StartDate)
                        .ToListAsync();

                    foreach (var batch in overlappingBatches)
                    {
                        if (TryParseTime(batch.StartTime, out TimeSpan existingStart) &&
                            TryParseTime(batch.EndTime, out TimeSpan existingEnd))
                        {
                            if (newStartTime < existingEnd && newEndTime > existingStart)
                            {
                                return Ok(new
                                {
                                    success = false,
                                    message = $"PrimaryFaculty '{data.PrimaryFacuity}' already has a batch '{batch.BatchName}' scheduled between {batch.StartDate:yyyy-MM-dd} {batch.StartTime} - {batch.EndTime}."
                                });
                            }
                        }
                    }

                    var newBatch = new Batch
                    {
                        Course = data.Course,
                        CourseId = data.CourseId,
                        BatchName = data.BatchName,
                        BatchCode = data.BatchCode,
                        Mode = data.Mode,
                        BranchOrCampus = data.BranchOrCampus,
                        PrimaryFacuity = data.PrimaryFacuity,
                        NotesToFaculty = data.NotesToFaculty,
                        StartDate = data.StartDate,
                        EndDate = data.EndDate,
                        DaysofWeek = data.DaysofWeek,
                        StartTime = data.StartTime,
                        EndTime = data.EndTime,
                        Location = data.Location,
                        SeatCapacity = data.SeatCapacity,
                        WaitlistCapacity = data.WaitlistCapacity,
                        Status = data.Status,
                        ShowBatchToStudent = data.ShowBatchToStudent,
                        IsActive = data.IsActive,
                        CreatedBy = data.UserId,
                        CreatedOn = DateTime.Now
                    };

                    await _dbContext.Batch.AddAsync(newBatch);
                    await _dbContext.SaveChangesAsync();
                    Log.DataLog($"{data.UserId}",$"Course {data.Course} with batch {data.BatchName} was created successfully by {data.UserId}.","Batch");

                    // Activity Batch Creation related logic
                    var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserID.ToString().ToLower() == data.UserId.ToString().ToLower());
                    var createdByName = user?.FullName ?? "Unknown User";
                    var userActivityLog = new UserActivityLog
                    {
                        SNType = "Batch Creation",
                        SNTital = "Batch Created",
                        SNDescription = $"Course '{data.Course}' with batch '{data.BatchName}' was created successfully by {createdByName}.",
                        SNActionUserId = data.UserId,
                        CreatedOn = DateTime.Now,
                        IsActive = true,
                        IsRead = false
                    };
                    _dbContext.UserActivityLog.Add(userActivityLog);
                    await _dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok(new { success = true, message = "Batch created successfully.",data = data});
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }


        [HttpGet("GetAllBatches")]
        public async Task<IActionResult> GetAllBatches()
        {
            try
            {
                var batchData = await _dbContext.Batch.OrderByDescending(x => x.CreatedOn).ToListAsync();
                return Ok(new { success = true, message = "Batch Data Extracted Successfully", data = batchData });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("GetBatchById")]
        public async Task<IActionResult> GetBatchById(int id)
        {
            try
            {
                var batchData = await _dbContext.Batch.FirstOrDefaultAsync(x => x.Id == id);
                return Ok(new { success = true, message = "Batch Data Extracted Successfully", data = batchData });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("DeleteBatchById")]
        public async Task<IActionResult> DeleteBatchById(int id, string? userId)
        {
            try
            {
                if (id <= 0)
                {
                    return Ok(new { success = false, message = "Batch Id Is required" });
                }
                if (string.IsNullOrEmpty(userId))
                {
                    return Ok(new { success = false, message = "UserId is required." });
                }
                var userExists = await _dbContext.Users
                    .AnyAsync(x => x.UserID.ToString().ToLower() == userId.ToString().ToLower());
                if (!userExists)
                {
                    return Ok(new { success = false, message = "UserId not found." });
                }
                var existingBatch = await _dbContext.Batch
                    .FirstOrDefaultAsync(x => x.Id == id);
                if (existingBatch == null)
                {
                    return Ok(new { success = false, message = $"Batch Not Found" });
                }
                _dbContext.Batch.Remove(existingBatch);
                await _dbContext.SaveChangesAsync();
                Log.DataLog($"{userId}", $"Batch Id {id} with Batch Name {existingBatch.BatchName} deleted successfully by {userId}", "Batch");
                var userActivityLog = new UserActivityLog
                {
                    SNType = "Batch Delection",
                    SNTital = "Batch Deleted",
                    SNDescription = $"Course '{existingBatch.Course}' with batch '{existingBatch.BatchName}' was deleted successfully.",
                    SNActionUserId = userId,
                    CreatedOn = DateTime.Now,
                    IsActive = true,
                    IsRead = false
                };
                _dbContext.UserActivityLog.Add(userActivityLog);
                await _dbContext.SaveChangesAsync();
                return Ok(new { success = true, message = $"Batch deleted successfully." });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
        }


        #endregion
    }
}
