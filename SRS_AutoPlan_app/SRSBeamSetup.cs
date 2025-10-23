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

using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;
using System.Windows.Media.Media3D;
using System.Windows;
using Lib3_ESAPI;
using AP_lib;

namespace SRSDetailsExtract
{
    public class SRSBeamSetup
    {
        

        public static Rect CollRect(List<Point3D> PTVCenters, double TableAngle)
        {
            Rect returnvalue = new Rect();
            
            List<Point3D> PTVCentersTable = new List<Point3D>();
            
            foreach (Point3D p in PTVCenters) PTVCentersTable.Add(p.RotCoordSys(new Vector3D(0.0, 1.0, 0.0), TableAngle));


            List<Point3D> PTVCentersGRot = new List<Point3D>();
            
            for (double i = 0.0; i <= 359.0; i += 1.0)
            {
                foreach (Point3D p in PTVCentersTable) PTVCentersGRot.Add(p.RotCoordSys(new Vector3D(0.0, 0.0, 1.0), i));
            }

            Point origin = new Point(PTVCentersGRot.Min(x => x.X), PTVCentersGRot.Min(x => x.Z));
            Size box = new Size(PTVCentersGRot.Max(x => x.X) - PTVCentersGRot.Min(x => x.X), PTVCentersGRot.Max(x => x.Z) - PTVCentersGRot.Min(x => x.Z));

            returnvalue = new Rect(origin, box);
            return returnvalue;

        }

        public static CollSettings GetCollsettings(Rect collrect)
        {
            double collmargin = 20.0;
            CollSettings returnvalue = new CollSettings();
            if (collrect.Width < collrect.Height)
            {
                returnvalue.CollAngle = 10.0d;
                returnvalue.X1 = collrect.Location.X - collmargin;
                returnvalue.X2 = collrect.Location.X + collrect.Width + collmargin;
                returnvalue.Y1 = collrect.Location.Y - collmargin;
                returnvalue.Y2 = collrect.Location.Y + collrect.Height + collmargin;

            }
            else
            {
                returnvalue.CollAngle = 80.0d;
                returnvalue.Y2 = -1 * (collrect.Location.X - collmargin);
                returnvalue.Y1 = -1 * (collrect.Location.X + collrect.Width + collmargin);
                returnvalue.X1 = collrect.Location.Y - collmargin;
                returnvalue.X2 = collrect.Location.Y + collrect.Height + collmargin;

            }

            return returnvalue;

        }


        static Size CollSpan(List<Point3D> PTVCenters, double TableAngle)
        {
            Size returnvalue = new Size();

            List<Point3D> PTVCentersRot = new List<Point3D>();
            foreach (Point3D p in PTVCenters)
            {
                PTVCentersRot.Add(p.RotCoordSys(new Vector3D(0.0, 1.0, 0.0), TableAngle));

            }

            double ipspan = 0.0f;
            double opspan = 0.0f;
            double iptemp = 0.0f;
            double optemp = 0.0f;
            for (int i = 0; i < PTVCentersRot.Count; i++)
            {

                for (int j = i + 1; j < PTVCentersRot.Count; j++)
                {
                    optemp = Math.Abs(PTVCenters[j].FromTo(PTVCenters[i]).DotProduct(new Point3D(0.0, 0.0, 1.0)));
                    iptemp = Math.Sqrt((PTVCenters[j].FromTo(PTVCenters[i]).Length() * PTVCenters[j].FromTo(PTVCenters[i]).Length()) - (optemp * optemp));
                    opspan = optemp > opspan ? optemp : opspan;
                    ipspan = iptemp > ipspan ? iptemp : ipspan;

                }
            }

            returnvalue = new Size(ipspan, opspan);
            return returnvalue;
        }

    }

    public class CollSettings
    {
        public double CollAngle { get; set; }
        public double X1 { get; set; }
        public double X2 { get; set; }
        public double Y1 { get; set; }
        public double Y2 { get; set; }

        public CollSettings()
        {
            X1 = -1.0;
            X2 = 1.0;
            Y1 = -1.0;
            Y2 = 1.0;
            CollAngle = 0.0;
        }

    }

    //public class OverlapStructuresInfo
    //{
    //    public string Stucture1 { get; set; }
    //    public string Structure2 { get; set; }

    //    public double Distance { get; set; }
    //    public double OverlapFracRelStruct2 { get; set; }

    //    public OverlapStructuresInfo(string s1, string s2, double dist, double ovlpfrac)
    //    {
    //        Stucture1 = s1;
    //        Structure2 = s2;
    //        Distance = dist;
    //        OverlapFracRelStruct2 = ovlpfrac;
    //    }
    //}

    public static class MyExtensions
    {

        //public static Point3D VVectorToPoint3D(this VVector v)
        //{
        //    return new Point3D(v.x, v.y, v.z);
        //}

        //public static Vector3D VVectorToVector3D(this VVector v)
        //{
        //    return new Vector3D(v.x, v.y, v.z);
        //}

        //public static VVector Point3DToVVector(this Point3D p)
        //{
        //    return new VVector(p.X, p.Y, p.Z);
        //}

        //public static Vector3D Point3DToVector3D(this Point3D p)
        //{
        //    return new Vector3D(p.X, p.Y, p.Z);
        //}


        //public static VVector Vector3DToVVector(this Vector3D v)
        //{
        //    return new VVector(v.X, v.Y, v.Z);
        //}

        //public static Rect3D BoundingBox(this List<Point3D> pl)
        //{
        //    Rect3D returnvalue = new Rect3D();

        //    Point3D origin = new Point3D(pl.Min(x => x.X), pl.Min(x => x.Y), pl.Min(x => x.Z));
        //    Size3D box = new Size3D(pl.Max(x => x.X) - pl.Min(x => x.X), pl.Max(x => x.Y) - pl.Min(x => x.Y), pl.Max(x => x.Z) - pl.Min(x => x.Z));
        //    returnvalue = new Rect3D(origin, box);

        //    return returnvalue;
        //}
        //public static Rect3D AddRect3D(this Rect3D rect, Rect3D addrect)
        //{

        //    Rect3D returnvalue = new Rect3D();

        //    if (rect.SizeX == 0.0 & rect.SizeY == 0.0 & rect.SizeZ == 0) { returnvalue = addrect; }
        //    else
        //    {
        //        List<double> xs = new List<double>();
        //        List<double> ys = new List<double>();
        //        List<double> zs = new List<double>();
        //        xs.Add(rect.X);
        //        xs.Add(rect.X + rect.SizeX);
        //        xs.Add(addrect.X);
        //        xs.Add(addrect.X + addrect.SizeX);

        //        ys.Add(rect.Y);
        //        ys.Add(rect.Y + rect.SizeY);
        //        ys.Add(addrect.Y);
        //        ys.Add(addrect.Y + addrect.SizeY);

        //        zs.Add(rect.Z);
        //        zs.Add(rect.Z + rect.SizeZ);
        //        zs.Add(addrect.Z);
        //        zs.Add(addrect.Z + addrect.SizeZ);

        //        Point3D origin = new Point3D(xs.Min(), ys.Min(), zs.Min());
        //        Size3D box = new Size3D(xs.Max() - xs.Min(), ys.Max() - ys.Min(), zs.Max() - zs.Min());

        //        returnvalue = new Rect3D(origin, box);
        //    }

        //    return returnvalue;

        //}

        //public static Point3D CrossProduct(this Point3D p3d0, Point3D p3d1)
        //{
        //    return new Point3D(p3d0.Y * p3d1.Z - p3d0.Z * p3d1.Y, -1 * (p3d0.X * p3d1.Z - p3d0.Z * p3d1.X), p3d0.X * p3d1.Y - p3d0.Y * p3d1.X);

        //}

        //public static double DotProduct(this Point3D p3d0, Point3D p3d1)
        //{
        //    return p3d0.X * p3d1.X + p3d0.Y * p3d1.Y + p3d0.Z * p3d1.Z;

        //}

        //public static double Length(this Point3D p3d0)
        //{
        //    return Math.Sqrt(p3d0.X * p3d0.X + p3d0.Y * p3d0.Y + p3d0.Z * p3d0.Z);
        //}

        //public static Point3D Norm(this Point3D p3d0)
        //{
        //    double l = p3d0.Length();

        //    return l == 0 ? new Point3D(double.NaN, double.NaN, double.NaN) : new Point3D(p3d0.X / l, p3d0.Y / l, p3d0.Z / l);

        //}

        //public static double Area(this Point3D p3d0, Point3D p3d1)
        //{
        //    return p3d0.CrossProduct(p3d1).Length() / 2.0;
        //}

        //public static Point3D FromTo(this Point3D p3d0, Point3D p3d1)
        //{

        //    return new Point3D(p3d1.X - p3d0.X, p3d1.Y - p3d0.Y, p3d1.Z - p3d0.Z);
        //}

        public static Rect3D RotCoordSys(this Rect3D rect, Vector3D rotaxis, double rotangle)
        {
            Rect3D returnvalue = new Rect3D();

            List<Point3D> pl = new List<Point3D>();
            pl.Add(new Point3D(rect.X, rect.Y, rect.Z));
            pl.Add(new Point3D(rect.X + rect.SizeX, rect.Y, rect.Z));
            pl.Add(new Point3D(rect.X, rect.Y, rect.Z + rect.SizeZ));
            pl.Add(new Point3D(rect.X + rect.SizeX, rect.Y + rect.SizeY, rect.Z));
            pl.Add(new Point3D(rect.X + rect.SizeX, rect.Y + rect.SizeY, rect.Z + rect.SizeZ));
            pl.Add(new Point3D(rect.X + rect.SizeX, rect.Y + rect.SizeY, rect.Z + rect.SizeZ));

            List<Point3D> plrot = new List<Point3D>();
            foreach (Point3D p in pl) plrot.Add(p.RotCoordSys(rotaxis, rotangle));

            Point3D origin = new Point3D(plrot.Min(x => x.X), plrot.Min(x => x.Y), plrot.Min(x => x.Z));
            Size3D box = new Size3D(plrot.Max(x => x.X) - plrot.Min(x => x.X), plrot.Max(x => x.Y) - plrot.Min(x => x.Y), plrot.Max(x => x.Z) - plrot.Min(x => x.Z));

            returnvalue = new Rect3D(origin, box);

            return returnvalue;

        }

        public static Point3D RotCoordSys(this Point3D p3d0, Vector3D rotaxis, double rotangle)
        {
            Point3D returnvalue = p3d0;
            rotaxis.Normalize();
            Matrix3D matrix = new Matrix3D();
            Quaternion q = new Quaternion(rotaxis, rotangle);
            matrix.Rotate(q);
            returnvalue = matrix.Transform(returnvalue);
            return returnvalue;

        }

        public static Point3D BaryCentricCoordinates(this Point3D point, Point3D tp0, Point3D tp1, Point3D tp2)
        {

            Point3D v01 = tp0.FromTo(tp1);

            Point3D v02 = tp0.FromTo(tp2);

            Point3D v0p = tp0.FromTo(point);

            double a = v01.Area(v02);

            double v = v01.Area(v0p) / a;

            double u = v02.Area(v0p) / a;

            return new Point3D(u, v, (1 - u - v));

        }

    }
}
