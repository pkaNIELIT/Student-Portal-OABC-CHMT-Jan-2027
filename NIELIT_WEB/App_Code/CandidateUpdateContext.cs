using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using EConnect.DAL;

namespace EConnect.NIELIT
{
    [Table("candUpdateRequest")]
    public class candUpdateRequest
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Int64 ID { get; set; }
        public Int64 requestNo { get; set; }
        public Int64 candID { get; set; }
        public Int32 courseID { get; set; }
        public String regnNo { get; set; }
        public Int32 updateFieldID { get; set; }
        public String changedValue { get; set; }
        public String FileUploadedPath { get; set; }
        public Int64 enterBy { get; set; }
        public DateTime enterdate { get; set; }
        public Int32 requestStatusID { get; set; }
        public Boolean requestFinalised { get; set; }
        public Int32? paymentStatusID { get; set; }
        public Boolean? feesVerified { get; set; }
        public DateTime? feesVerifiedOn { get; set; }
        public Int64? feesVerifiedBy { get; set; }
        public Int64? demandNoteID { get; set; }
        public Boolean? docsVerified { get; set; }
        public Boolean? whetherDiscarded { get; set; }
        public Int32? reUploadDocument { get; set; }
        public Boolean? UploadbyHO { get; set; }
        public Decimal? feeAmount { get; set; }
        public Int32? feeTypeID { get; set; }
        public Boolean? isFeeApplicable { get; set; }
        public String fieldName { get; set; }
        public String remarks { get; set; }
        public Int32? UpdationServiceID { get; set; }
        public Boolean? sentForApproval { get; set; }
        public Decimal? feesAmt { get; set; }

        [ForeignKey("courseID")]
        public virtual Course Course { get; set; }
    }

    [Table("UpdateRequestDemandNote")]
    public class UpdateRequestDemandNote
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Int64 ID { get; set; }
        public DateTime UpdateRequestDate { get; set; }
        public Int32 FeeTypeID { get; set; }
        public Int32 PaymentModeID { get; set; }
        public Int32 DemandNoteTypeID { get; set; }
        public Decimal Amount { get; set; }
        public Int32 PaymentStatusID { get; set; }
        public Int64 CreatedBy { get; set; }
        public Int32 CourseCategoryID { get; set; }
        public Int32 CourseID { get; set; }
        public Int32 ServiceID { get; set; }
    }

    [Table("UpdateRegnMaster")]
    public class UpdateRegnMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Int32 ID { get; set; }
        public String fieldName { get; set; }
        public String displayName { get; set; }
        public String isFeeApplicable { get; set; }
        public Decimal feesAmt { get; set; }
    }
}

namespace LocalWebFixes
{
    public class CandidateUpdateContext : EConnectContext
    {
        public DbSet<EConnect.NIELIT.candUpdateRequest> candidateUpdateRequest
        {
            get { return this.Set<EConnect.NIELIT.candUpdateRequest>(); }
        }

        public DbSet<EConnect.NIELIT.UpdateRequestDemandNote> UpdateRequestDemandNotes
        {
            get { return this.Set<EConnect.NIELIT.UpdateRequestDemandNote>(); }
        }

        public DbSet<EConnect.NIELIT.UpdateRegnMaster> UpdateRegnMasters
        {
            get { return this.Set<EConnect.NIELIT.UpdateRegnMaster>(); }
        }
    }
}
