//NOTICE: © 2022 The Regents of the University of Michigan
//The Chuck Mayo Lab - https://medicine.umich.edu/dept/radonc/research/research-laboratories/physics-laboratories 
//The software is solely for non-commercial, non-clinical research and education use in support of the publication.
//It is a decision support tool and not a surrogate for professional clinical guidance and oversight.
//The software calls APIs that are owned by Varian Medical Systems, Inc. (referred to here as Varian),
//and you should be aware you will need to obtain an API license from Varian in order to be able to use those APIs.
//Extending the [No Liability] aspect of these terms, you agree that as far as the law allows,
//Varian and Michigan will not be liable to you for any damages arising out of these terms or the use or nature of the software,
//under any kind of legal claim, and by using the software, you agree to indemnify the licensor and Varian in the event that the
//licensor or Varian is joined in any lawsuit alleging injury or death or any other type of damage (e.g., intellectual property infringement)
//arising out of the dissemination or use of the software.

using Lib2;
using Lib3_ESAPI;
using Logger3_namespace;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;

namespace AutoPlan_VMs
{
    public static partial class EsapiExtensions
    {

        public static IEnumerable<Tuple<Course, PlanningItem>> GetPlanningItems(this Patient patient)
        {
            var planningItems = new List<Tuple<Course, PlanningItem>>();

            if (patient.Courses != null)
            {
                foreach (var course in patient.Courses)
                {
                    if (course.PlanSetups != null && course.PlanSetups.Count() > 0)
                    {
                        planningItems.AddRange(course.PlanSetups
                            .Select(p => new Tuple<Course, PlanningItem>(course, p)));
                    }

                    if (course.PlanSums != null && course.PlanSums.Count() > 0)
                    {
                        planningItems.AddRange(course.PlanSums
                            .Select(p => new Tuple<Course, PlanningItem>(course, p)));
                    }

                    if ((course.PlanSetups == null && course.PlanSums == null) || (course.PlanSetups.Count() == 0 && course.PlanSums.Count() == 0))
                    {
                        planningItems.Add(new Tuple<Course, PlanningItem>(course, null));
                    }
                }
            }

            return planningItems;
        }

        public static StructureApprovalStatus GetApprovalStatus_2(this Structure str)
        {
            return str.ApprovalHistory.OrderByDescending(a => a.ApprovalDateTime).First().ApprovalStatus;
        }

        public static StructureSet Copy_a_StructureSet(this Patient curpat, string oldID, string newID)
        {

            StructureSet new_strS = null; 

            if (curpat.StructureSets.Any(t => t.Id == newID))
            {
                throw new Exception($"Structure Set {newID} already exist in this patient.");
            }

            try
            {
                new_strS = curpat.StructureSets.Single(ss => ss.Id == oldID).Copy();
                new_strS.Id = newID;

                var msg = string.Format($"\n\nCopy StructureSet [{oldID}] to create new StructureSet [{newID}]");

                Informer.Inform(msg);

                Log3_static.Information(msg + " --- logger3_static");

            }
            catch (System.InvalidOperationException ex)
            {
                string msg = ex.Message + $"The Structure Sets does not contain Exactly One structure set named: [{oldID}]." +
                    $"\n\nPlease create this set if it is missing, or rename some sets if there are duplicates.";

                Log3_static.Information(msg + " --- logger3_static");

                throw new Exception(msg);
            }

            return new_strS;
        }

        public static Course Add_or_Select_Course(this Patient curpat, string CourseID)
        {
            Course curcourse = null;

            // if Course with specified Course ID exist.
            if (curpat.Courses.Where(x => x.Id == CourseID).Any())
            {
                curcourse = curpat.Courses.Where(x => x.Id == CourseID).Single();
                Informer.Inform(string.Format("Use Existing Course: {0}", CourseID));
            }

            if (curcourse == null)
            {
                curcourse = curpat.AddCourse();
                curcourse.Id = CourseID;
                Informer.Inform(string.Format("Created New Course: {0}", CourseID));
            }
            return curcourse;
        }


        public static ExternalPlanSetup Add_or_Select_Plan(this Course curcourse, string PlanID, StructureSet strS)
        {
            ExternalPlanSetup cureps;

            if (curcourse.ExternalPlanSetups.Where(x => x.Id == PlanID).Any())
            {
                cureps = curcourse.ExternalPlanSetups.Single(x => x.Id == PlanID);
                   
                Informer.Inform(string.Format("Use Existing Plan: {0}\n", PlanID));
            }
            else
            {
                cureps = curcourse.AddExternalPlanSetup(strS);
                cureps.Id = PlanID;
                Informer.Inform(string.Format("Created New Plan: {0}\n", PlanID));
            }

            return cureps;
        }
    }
}

