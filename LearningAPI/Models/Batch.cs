using System.ComponentModel.DataAnnotations;

namespace LearningAPI.Controllers
{
    public class Batch
    {
        [Key]
        public int Id { get; set; }
        public int? CourseId { get; set; }
        public string? Course { get; set; }
        public string? BatchName { get; set; }
        public string? BatchCode { get; set; }
        public string? Mode { get; set; }
        public string? BranchOrCampus { get; set; }
        public string? PrimaryFacuity { get; set; }
        public string? NotesToFaculty { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? DaysofWeek { get; set; }
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public string? Location { get; set; }
        public int? SeatCapacity { get; set; }
        public string? WaitlistCapacity { get; set; }
        public string? Status { get; set; }
        public bool? ShowBatchToStudent { get; set; }
        public bool? IsActive { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public string? ModifiedBy { get; set; }

    }

    public class BatchDto
    {
        [Key]
        public int Id { get; set; }
        public string? UserId { get; set; }
        public int? CourseId { get; set; }
        public string? Course { get; set; }
        public string? BatchName { get; set; }
        public string? BatchCode { get; set; }
        public string? Mode { get; set; }
        public string? BranchOrCampus { get; set; }
        public string? PrimaryFacuity { get; set; }
        public string? NotesToFaculty { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? DaysofWeek { get; set; }
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public string? Location { get; set; }
        public int? SeatCapacity { get; set; }
        public string? WaitlistCapacity { get; set; }
        public string? Status { get; set; }
        public bool? ShowBatchToStudent { get; set; }
        public bool? IsActive { get; set; }
    }
}
