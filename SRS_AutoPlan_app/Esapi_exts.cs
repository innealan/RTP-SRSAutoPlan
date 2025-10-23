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

using Logger3_namespace;
using OutcomesStatsLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;

namespace Lib3_ESAPI
{
    public static partial class Esapi_exts
    {

        public static int cnt_GetStr = 0;

        public static int cnt_GetStr_Simple = 0;


        public static StructureApprovalStatus GetApprovalStatus(this Structure str)
        {
            return str.ApprovalHistory.OrderByDescending(a => a.ApprovalDateTime).First().ApprovalStatus;
        }


        public static bool has(this StructureSet strS, string strName) // Ignore cases
        {
            return strS.Structures.Any(t => t.Id.ToUpper() == strName.ToUpper());
        }

        public static bool has_caret_nn(this StructureSet strS, string strName)
        {
            if (strS.has(strName)) return true;

            string pattern = "^" + strName + "\\^[0-9]{1,3}$"; // TTT need to be tested

            return strS.Structures.Any(t => Regex.Match(t.Id, pattern, RegexOptions.IgnoreCase).Success);
        }


        public static bool has_ID_caret_nn(this List<string> allStrNames, string strName)
        {
            
            if (allStrNames.Any(t => t.ToUpper() == strName.ToUpper())) return true;

            string pattern = "^" + strName + "\\^[0-9]{1,3}$"; // TTT need to be tested

            return allStrNames.Any(t => Regex.Match(t, pattern, RegexOptions.IgnoreCase).Success);
        }

        public static bool has_ID(this List<string> allStrNames, string strName)
        {

            return allStrNames.Any(t => t.ToUpper() == strName.ToUpper());
        }


        public static string get_ID_caret_nn(this List<string> allStrNames, string strName)
        {
            if(allStrNames.has_ID(strName)){ 

                string rv1 = allStrNames.get_ID(strName);

                return rv1;
            }

            string pattern = "^" + strName + "\\^[0-9]{1,3}$"; // TTT need to be tested

            string rv = allStrNames.FirstOrDefault(t => Regex.Match(t, pattern, RegexOptions.IgnoreCase).Success);

            return rv;
        }

        public static string get_ID(this List<string> allStrNames, string strName)
        {
            string rv = allStrNames.Single(t => t.ToUpper() == strName.ToUpper());
           
            return rv;
        }


        public static bool has_exact(this StructureSet strS, string strName) // exact in case as well.
        {
            return strS.Structures.Any(t => t.Id == strName);
        }

        public static Structure get(this StructureSet strS, string strName)
        {
            Log3_static.Information($"get({strName}) --- count: {cnt_GetStr, 10}");

            var rv = strS.Structures.Single(t => t.Id.ToUpper() == strName.ToUpper());

            cnt_GetStr++;

            return rv;
        }

        public static Structure get_Simple(this StructureSet strS, string strName)
        {
            Log3_static.Information($"get_Simple({strName}) --- count: {cnt_GetStr_Simple, 20}");

            cnt_GetStr_Simple++;

            return strS.Structures.Single(t => t.Id.ToUpper() == strName.ToUpper());
        }

        public static Structure get_caret_nn(this StructureSet strS, string strName)
        {
            if (strS.has(strName)) return strS.get(strName);

            string pattern = "^" + strName + "\\^[0-9]{1,3}$"; // TTT need to be tested


            Log3_static.Information($"get_caret_nn({strName}) --- count: {cnt_GetStr, 10}");

            var rv = strS.Structures.First(t => Regex.Match(t.Id, pattern, RegexOptions.IgnoreCase).Success);
        
            cnt_GetStr++;

            return rv;
        }


        public static Structure get_or_null(this StructureSet strS, string strName)
        {
            if (string.IsNullOrEmpty(strName)) return null;


            Log3_static.Information($"get_or_null({strName}) --- count: {cnt_GetStr, 10}");

            var rv = strS.Structures.SingleOrDefault(t => t.Id.ToUpper() == strName.ToUpper());

            cnt_GetStr++;

            return rv;
        }


        public static Structure get_exact(this StructureSet strS, string strName)
        {
            Log3_static.Information($"get_exact({strName}) --- count: {cnt_GetStr, 10}");

            var rv = strS.Structures.Single(t => t.Id == strName);

            cnt_GetStr++;

            return rv;
        }


        public static string ToString_withVolume(this Structure str)
        {
            if (str == null) return string.Format("{0,3}", "");
            return string.Format("{0} {1}", str.Id, string.Format("({0:F2}cc)", str.Volume));
        }

        //public static string ToString_withVolume(this Structure str) // leave Empty spaces if str is null.
        //{
        //    if (str == null) return string.Format("{0,47}", "");
        //    //if (str == null) return "";
        //    return string.Format("{0,-16} {1,-12}", str.Id, string.Format("({0:F2}cc)", str.Volume));
        //}


        public static string ToString_VolDates(this Structure str)
        {
            string msg = str.Id + " " + Math.Round(str.Volume, 4) + "\n" +
                (str.IsHighResolution ? "HighRes" : "LowRes") + "\n" +
                str.ApprovalHistory.OrderByDescending(a => a.ApprovalDateTime).First().ApprovalStatus.ToString() + " " +
                str.ApprovalHistory.OrderByDescending(a => a.ApprovalDateTime).First().ApprovalDateTime.ToString() +
                "\nModification Date: " + str.HistoryDateTime.ToString();
            return msg;
        }

        public static StructureSetSummary Generate_StructureSetSummary(this StructureSet StrS, LogPoint lpv, string LogPointComment = "")
        {
            var sil = new StructureSetSummary(lpv, LogPointComment, StrS);

            return sil;
        }
    }

}

