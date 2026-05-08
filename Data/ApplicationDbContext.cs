using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<PasswordResetRequest> PasswordResetRequests => Set<PasswordResetRequest>();
    public DbSet<Announcement> Announcements => Set<Announcement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(user => user.StudentNumber).IsUnique();
            entity.Property(user => user.MustChangePassword).HasDefaultValue(false);

            entity.HasOne(user => user.Parent)
                .WithMany(parent => parent.Children)
                .HasForeignKey(user => user.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(user => user.BranchSubject)
                .WithMany(subject => subject.Teachers)
                .HasForeignKey(user => user.BranchSubjectId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Subject>(entity =>
        {
            entity.HasIndex(subject => subject.Name).IsUnique();
            entity.Property(subject => subject.Name).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Assignment>(entity =>
        {
            entity.Property(assignment => assignment.Title).HasMaxLength(150).IsRequired();
            entity.Property(assignment => assignment.Description).HasMaxLength(4000);
            entity.Property(assignment => assignment.ClassName).HasMaxLength(30).IsRequired();
            entity.Property(assignment => assignment.AssignmentFilePath).HasMaxLength(500);
            entity.Property(assignment => assignment.AssignmentOriginalFileName).HasMaxLength(255);

            entity.HasOne(assignment => assignment.Subject)
                .WithMany(subject => subject.Assignments)
                .HasForeignKey(assignment => assignment.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(assignment => assignment.Teacher)
                .WithMany(user => user.AssignmentsCreated)
                .HasForeignKey(assignment => assignment.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Submission>(entity =>
        {
            entity.Property(submission => submission.Description).HasMaxLength(2000);
            entity.Property(submission => submission.FilePath).HasMaxLength(500).IsRequired();
            entity.Property(submission => submission.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(submission => submission.TeacherFeedback).HasMaxLength(1000);
            entity.Property(submission => submission.Grade).HasPrecision(5, 2);

            entity.HasIndex(submission => new { submission.AssignmentId, submission.StudentId }).IsUnique();

            entity.HasOne(submission => submission.Assignment)
                .WithMany(assignment => assignment.Submissions)
                .HasForeignKey(submission => submission.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(submission => submission.Student)
                .WithMany(user => user.Submissions)
                .HasForeignKey(submission => submission.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PasswordResetRequest>(entity =>
        {
            entity.HasIndex(request => request.StudentId);
            entity.HasIndex(request => request.IsCompleted);

            entity.HasOne(request => request.Student)
                .WithMany()
                .HasForeignKey(request => request.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(request => request.CompletedByTeacher)
                .WithMany()
                .HasForeignKey(request => request.CompletedByTeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(request => request.CompletedByAdmin)
                .WithMany()
                .HasForeignKey(request => request.CompletedByAdminId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Announcement>(entity =>
        {
            entity.Property(announcement => announcement.ClassName).HasMaxLength(30).IsRequired();
            entity.Property(announcement => announcement.Message).HasMaxLength(1000).IsRequired();

            entity.HasIndex(announcement => announcement.ClassName);
            entity.HasIndex(announcement => announcement.IsActive);

            entity.HasOne(announcement => announcement.Teacher)
                .WithMany()
                .HasForeignKey(announcement => announcement.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
