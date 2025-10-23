using VMS.TPS.Common.Model.API;

namespace Lib3_ESAPI
{
    public class PTV_n_Rings
    {
        public PTV_n_Rings(int i) { xx = i; }

        private int _xx;
        public int xx
        {
            get { return _xx; }
            set { _xx = value; }
        }

        private string _ixx;
        public string ixx
        {
            get { return _ixx; }
            set { _ixx = value; }
        }



        //private Structure _PTVxx;
        //public Structure PTVxx
        //{
        //    get { return _PTVxx; }
        //    set { _PTVxx = value; PTVxx_Id = value.Id; }
        //}

        private string _PTVxx_Id;
        public string PTVxx_Id
        {
            get { return _PTVxx_Id; }
            set { _PTVxx_Id = value; }
        }


        //private Structure _GTVxx;
        //public Structure GTVxx
        //{
        //    get { return _GTVxx; }
        //    set { _GTVxx = value; GTVxx_Id = value.Id; }
        //}
        public string GTVxx_Id;


        //private Structure _zHDRingxx;
        //public Structure zHDRingxx
        //{
        //    get { return _zHDRingxx; }
        //    set { _zHDRingxx = value; zHDRingxx_Id = value.Id; }
        //}
        public string zHDRingxx_Id;


        //private Structure _zMDRingxx;
        //public Structure zMDRingxx
        //{
        //    get { return _zMDRingxx; }
        //    set { _zMDRingxx = value; zMDRingxx_Id = value.Id; }
        //}
        public string zMDRingxx_Id;


        //private Structure _zGTVxxopt;
        //public Structure zGTVxxopt
        //{
        //    get { return _zGTVxxopt; }
        //    set { _zGTVxxopt = value; zGTVxxopt_Id = value.Id; }
        //}
        public string zGTVxxopt_Id;


        private double _RxDose = 0;
        public double RxDose
        {
            get { return _RxDose; }
            set { _RxDose = value; }
        }

        private double _vol_PTV;
        public double vol_PTV
        {
            get { return _vol_PTV; }
            set { _vol_PTV = value; }
        }

        public bool has_both_rings_and_zGTVopt() { return zHDRingxx_Id != null && zMDRingxx_Id != null && zGTVxxopt_Id != null; }
        public bool has_both_rings() { return zHDRingxx_Id != null && zMDRingxx_Id != null; }
        public bool has_no_ring_nor_zGTVopt() { return zHDRingxx_Id == null && zMDRingxx_Id == null && zGTVxxopt_Id == null; }
        public bool has_no_ring() { return zHDRingxx_Id == null && zMDRingxx_Id == null; }

        public string ToString_Existing_Rings()
        {
            return zHDRingxx_Id + (zHDRingxx_Id != null && zMDRingxx_Id != null ? "   " : "") + zMDRingxx_Id;
        }

        public string ToString_Existing_Rings_n_zGTVopt()
        {
            return ToString_Existing_Rings() + (zMDRingxx_Id != null && zGTVxxopt_Id != null ? "   " : "") + zGTVxxopt_Id;
        }

        public string ToString_Rings_To_Be_Create()
        {
            return (zHDRingxx_Id == null ? "zHDRing" + ixx + "  " : "") +
                   (zMDRingxx_Id == null ? "zMDRing" + ixx : "");
        }

        public string ToString_Rings_n_zGTVopt_To_Be_Created()
        {
            return ToString_Rings_To_Be_Create() + (zGTVxxopt_Id == null ? "  zGTV" + xx.ToString("00") + "opt" : "");
        }

        //public string ToString_PTV_n_GTV_withVolume()
        //{
        //    return PTVxx.ToString_withVolume() + "  " + GTVxx.ToString_withVolume();
        //}

        public string ToString_PTV_n_GTV_withoutVolume()
        {
            return PTVxx_Id + "  " + GTVxx_Id;
        }
    }
}
