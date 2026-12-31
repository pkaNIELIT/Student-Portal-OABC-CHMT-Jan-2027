using System;
using System.Linq;
using EConnect.DAL;

public static class validateProjectBatchSize
{
    public static bool IsBatchLimitAvailable(int projectId, int courseId, int centreId, int batchId)
    {
        using (NIELITMISContext context = new NIELITMISContext())
        {
            DateTime today = DateTime.Today;

            var rule = context.batchSize
                .Where(r => r.ProjectID == projectId
                            && r.CourseID == courseId
                            && r.CentreID == centreId
                            && (!r.EffectiveFrom.HasValue || r.EffectiveFrom.Value <= today)
                            && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value >= today))
                .OrderByDescending(r => r.EffectiveFrom)
                .FirstOrDefault();

            if (rule == null || rule.MaxCandInBatch <= 0)
                return true;

            long used = context.NielitCentreStudent
                .Count(s => s.projectId == projectId
                            && s.CourseID == courseId
                            && s.InstituteID == centreId
                            && s.batch_ID == batchId
                            && s.whetherProjectStudent);

            return used < rule.MaxCandInBatch;
        }
    }
}
