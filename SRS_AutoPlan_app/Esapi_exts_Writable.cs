using Logger3_namespace;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;

namespace Lib3_ESAPI
{
    public static class Esapi_exts_Writable
    {

        public static int cnt_AddStructure = 0;



        public static Structure Get_or_Add_structure(this StructureSet strS, string DICOM_type, string StrName)
        {
            if (strS.has(StrName))
            {
                return strS.get(StrName);
            }
            else
            {
                Log3_static.Information($"Get_or_Add_structure({StrName}) --- count: {cnt_AddStructure, 30}");

                var rv =  strS.AddStructure(DICOM_type, StrName);

                cnt_AddStructure++;

                return rv;
            }

        }


        public static Structure Add_structure_and_check(this StructureSet strS, string DICOM_type, string StrName, Application app = null)
        {
            var s = strS.AddStructure(DICOM_type, StrName);
            //app?.SaveModifications();

            if(s.DicomType != DICOM_type)
            {
                throw new Exception($"Newly created str {StrName} has DICOM type [{s.DicomType}] instead of the specified [{DICOM_type}]!");
            }

            if(s.Id != StrName)
            {
                throw new Exception($"Newly created str [{s.Id}] doesn't have the assigned name [{StrName}]!");
            }

            return s;
        }


        public static void remove_structure_if_exist(this StructureSet strS, string StrName)
        {
            if(strS.Structures.Any(t => t.Id.ToUpper() == StrName.ToUpper()))
            {
                strS.RemoveStructure(strS.Structures.Single(t => t.Id.ToUpper() == StrName.ToUpper()));
            }
        }


        public static Structure Get_or_Create_zTemp_str(this StructureSet strS, string TempStrName)
        {
            if (strS.Structures.Any(t => t.Id == TempStrName))
            {
                return strS.Structures.Single(t => t.Id == TempStrName);
            }

            // in case of different capitalization, remove and recreate.
            if (strS.Structures.Any(t => t.Id.ToUpper() == TempStrName.ToUpper() && t.Id != TempStrName))
            {
                var str = strS.Structures.Single(t => t.Id.ToUpper() == TempStrName.ToUpper() && t.Id != TempStrName);

                strS.RemoveStructure(str);

                //throw new Exception($"Temporary structure cann not be created or retrieved, since there is an existing structure with the same name {TempStrName} but differernt capitalization {str.Id}");
            }

            Log3_static.Information($"Get_or_Create_zTemp_str({TempStrName}) --- count: {cnt_AddStructure, 30}");

            var rv =  strS.AddStructure("ORGAN", TempStrName);

            cnt_AddStructure++;

            return rv;

        }

        public static void Remove_zTemp_str_if_exist(this StructureSet strS, string TempStrName)
        {
            if (strS.Structures.Any(t => t.Id.ToUpper() == TempStrName.ToUpper()))
            {
                strS.RemoveStructure(strS.Structures.Single(t => t.Id.ToUpper() == TempStrName.ToUpper()));
            }
        }

    }

}
