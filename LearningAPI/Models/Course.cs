using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

namespace LearningAPI.Models
{
    public class Course
    {
        [Key]
        public int Id { get; set; }
        public string? CourseTitle { get; set; }
        public string? SubtitleOrTagline { get; set; }
        public string? CategoryOrDepartment { get; set; }
        public string? Badge { get; set; }
        public string? Language { get; set; }
        public DateTime? LastUpdatedDate { get; set; }
        public string? LearningOutcomes { get; set; }
        public string? CourseDescription { get; set; }
        public decimal? BasePrice { get; set; }
        public string? Currency { get; set; }
        public decimal? DiscountedPrice { get; set; }
        public int? ProjectsCount { get; set; }
        public int? ResourcesCount { get; set; }
        public bool? LifeTimeAccess { get; set; }
        public bool? IssueCertificates { get; set; }
        public string? InstructorName { get; set; }
        public string? InstructorTitle { get; set; }
        public string? ShortBio { get; set; }
        public string? Level { get; set; }
        public string? Mode { get; set; }
        public string? Prerequisites { get; set; }
        public string? TargetAudience { get; set; }
        public string? TotalDuration { get; set; }
        public string? Status { get; set; }
        public bool? IsActive { get; set; } = true;
        public string? InstructorProfilePath { get; set; }
        public string? InstructorPicDbPath { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public string? ModifiedBy { get; set; }
        // Add this fields if the IssueCertificates == True
        public string? CertificateTemplate { get; set; }
        // Eligibility Rules
        public decimal? MinimumCompletion { get;set; }
        public decimal? MinimumPassingScore { get;set; }
        public decimal? MinimumAttendance { get;set; }
        public bool? AllDuesCleared { get;set; }
        // Verification & Delivary
        public bool? EnableQRVerification { get;set; }
        public bool? AllowStudentsToDownloadPDF { get;set; }
        public bool? SendCerificateViaEmailOnIssue { get;set; }

    }

    public class CourseDto
    {
        [Key]
        public int? Id{ get; set; }
        public string? UserId { get; set; }
        public string? CourseTitle { get; set; }
        public string? SubtitleOrTagline { get; set; }
        public string? CategoryOrDepartment { get; set; }
        public string? Badge { get; set; }
        public string? Language { get; set; }
        public DateTime? LastUpdatedDate { get; set; }
        public string? LearningOutcomes { get; set; }
        public string? CourseDescription { get; set; }
        public decimal? BasePrice { get; set; }
        public string? Currency { get; set; }
        public decimal? DiscountedPrice { get; set; }
        public int? ProjectsCount { get; set; }
        public int? ResourcesCount { get; set; }
        public bool? LifeTimeAccess { get; set; }
        public bool? IssueCertificates { get; set; }
        public string? InstructorName { get; set; }
        public string? InstructorTitle { get; set; }
        public string? ShortBio { get; set; }
        public string? Level { get; set; }
        public string? Mode { get; set; }
        public string? Prerequisites { get; set; }
        public string? TargetAudience { get; set; }
        public string? TotalDuration { get; set; }
        public string? Status { get; set; }
        public bool? IsActive { get; set; }
        public string? CertificateTemplate { get; set; }
        public decimal? MinimumCompletion { get; set; }
        public decimal? MinimumPassingScore { get; set; }
        public decimal? MinimumAttendance { get; set; }
        public bool? AllDuesCleared { get; set; }
        public bool? EnableQRVerification { get; set; }
        public bool? AllowStudentsToDownloadPDF { get; set; }
        public bool? SendCerificateViaEmailOnIssue { get; set; }
        public IFormFile? ProfilePic { get; set; }
        public List<CurriculumDto>? Curriculum { get; set; }
        public List<IFormFile>? Documents { get; set; }
    }

    public class Curriculum
    {
        [Key]
        public int Id { get; set; }
        public int? CourseId { get; set; }
        public string? SectionTitle { get; set; }
        public string? Description { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public string? ModifiedBy { get; set; }
    }

    public class CurriculumDto
    {
        [Key]
        public int Id { get; set; }
        public int? CourseId { get; set; }
        public string? SectionTitle { get; set; }
        public string? Description { get; set; }
    }



}
