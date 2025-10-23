using Logger3_namespace;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Markup;
using VMS.TPS.Common.Model.API;

namespace Lib3_ESAPI
{
    public class Contour_summary_on_image_plan
    {
        public Contour_summary_on_image_plan(int z, int nsegonplane, int seg_index, int nptsinseg, double zplane)
        {
            this.z = z;
            this.nsegonplane = nsegonplane;
            this.seg_index = seg_index;
            this.nptsinseg = nptsinseg;
            this.zplane = zplane;
        }
        public int z, nsegonplane, seg_index, nptsinseg;
        public double zplane; // zplane coordinates

        public override string ToString()
        {
            return $"z:{z}; {nsegonplane}; {seg_index}; {nptsinseg}; {zplane};";
        }
    }

    public static partial class Esapi_exts
    {

        public static List<Contour_summary_on_image_plan> ContoursSummary(StructureSet StrSet, string strID)
        {
            if (!StrSet.Structures.Any(t => t.Id == strID))
            {
                throw new Exception($"{strID} is not in the current structure set {StrSet.Id}. It's contour summary cannot be generated.");
            }

            Structure str = StrSet.Structures.Single(t => t.Id == strID);

            List<Contour_summary_on_image_plan> ccount = new List<Contour_summary_on_image_plan>();

            if (str.IsEmpty) return ccount;

            for (int z = 0; z < StrSet.Image.ZSize; z++)
            {
                double zplane = (StrSet.Image.ZDirection.z * StrSet.Image.ZRes * z) + StrSet.Image.Origin.z;

                if (zplane < str.MeshGeometry.Bounds.Z - 1 || zplane > str.MeshGeometry.Bounds.Z + str.MeshGeometry.Bounds.SizeZ + 1)
                {
                    continue;   // This is to save some computation below. Add a +/- 1 mm buffer to safeguard numerical inaccuracy.
                }

                var cop = str.GetContoursOnImagePlane(z);

                int nsegonplane = cop.GetUpperBound(0) + 1;

                if (nsegonplane > 0)
                {
                    for (int j = 0; j < nsegonplane; j++)
                    {
                        var nptsinseg = cop[j].GetUpperBound(0);
                        ccount.Add(new Contour_summary_on_image_plan(z, nsegonplane, j, nptsinseg, zplane));
                    }
                }
            }

            if (!ccount.Any())
            {
                string msg = $"Structure [{strID}] has volumn {str.Volume}cc, but produce no contour Summary. str.MeshGeometry.Bounds.Z: {str.MeshGeometry.Bounds.Z} str.MeshGeometry.Bounds.SizeZ: {str.MeshGeometry.Bounds.SizeZ}";

                Log3_static.Warning(msg);

                throw new Exception(msg);
            }

            return ccount;
        }
    }
}
