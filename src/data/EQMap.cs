using System;

using System.IO;


using System.Data;

using System.Text;

using System.Drawing;

using System.Collections;

using System.Globalization;

using System.ComponentModel;

using System.Drawing.Drawing2D;

using System.Text.RegularExpressions;

using System.Runtime.InteropServices;



using Structures;



namespace myseq {



    // Does the map loading etc.

    public class EQMap

    {


        private IRowList SpawnList = null;

        private IRowList SpawnTimerList = null;

        private IRowList GroundItemList = null;

        private bool initialized = false;


        public EQData eq = null;

        

        // Events

        public delegate void ExitMapHandler(EQMap Map);

        public event ExitMapHandler ExitMap; // Fires when the map is unloaded



        public delegate void EnterMapHandler(EQMap Map);

        public event EnterMapHandler EnterMap; // Fires when the map is loaded



        /// <summary>The lines and labels of the map were removed, maybe to load others.</summary>
        public event Action MapCleared;

        protected void OnExitMap()        

        {

            LogLib.WriteLine("Entering OnExitMap",LogLevel.Trace);

            if (ExitMap!=null)

            {

                ExitMap(this);

            }

            eq.selectedID = 99999;
            eq.SpawnX = -1.0f;
            eq.SpawnY = -1.0f;

            LogLib.WriteLine("Exiting OnExitMap",LogLevel.Trace);

        }

        

        protected void OnEnterMap()        

        {

            LogLib.WriteLine("Entering OnEnterMap",LogLevel.Trace);

            

            if (EnterMap!=null)

            {

                EnterMap(this);

            }

            LogLib.WriteLine("Exiting OnEnterMap",LogLevel.Trace);

        }

        

        public void SetComponents(IRowList SpawnList, IRowList SpawnTimerList, IRowList GroundItemList, EQData eq)

        {

            this.SpawnList=SpawnList;

            this.SpawnTimerList=SpawnTimerList;

            this.GroundItemList = GroundItemList;

            this.eq=eq;

            initialized = true;

        }

        public void NewMap()
        {
            OnEnterMap();
        }

    

        public void ClearMap() 

        {

            LogLib.WriteLine("Entering EQMap.ClearMap()", LogLevel.Trace);

            try {                           

                if (!initialized) { throw new Exception("EQMapManager not initialized yet"); }

                eq.Clear();

                SpawnList.Clear();
                SpawnTimerList.Clear();
                GroundItemList.Clear();
                foreach (SPAWNTIMER st in eq.mobsTimers.mobsTimer2.Values)
                    st.row = null;

                eq.mobsTimers.ResetTimers();

            }

            catch (Exception ex) {LogLib.WriteLine("Error with ClearMap:", ex);}

            LogLib.WriteLine("Exiting EQMap.ClearMap()", LogLevel.Trace);

        }



        public void loadDummyMap(string mapname) 

        {

            LogLib.WriteLine("Entering EQMap.loadDummyMap()", LogLevel.Trace);

            OnExitMap();           

            ClearMap();

            eq.zoneMap.ClearMapStructures();

            MapCleared?.Invoke();

            eq.zoneMap.shortname = mapname;

            //eq.NewZone = true;
            OnEnterMap();

            LogLib.WriteLine("Exiting EQMap.loadDummyMap()", LogLevel.Trace);

        }



        public bool loadMap(string filename) {

            LogLib.WriteLine("Entering EQMap.loadMap(filename='"+filename+"')", LogLevel.Trace);

            eq.mobsTimers.ResetTimers();



            OnExitMap();

            ClearMap();



            eq.zoneMap.ClearMapStructures();

            MapCleared?.Invoke();

            bool rc = eq.zoneMap.loadMapInternal(filename);

            if (rc)
            {

                eq.zoneMap.OptimizeMap();

                eq.zoneMap.CalculateMapLinePens(); // pre-calculate all pen colors used for map drawing.

                //eq.NewZone = true;
                OnEnterMap();
            }
            

            LogLib.WriteLine("Exiting EQMap.loadMap(), rc="+rc, LogLevel.Trace);

            return rc;

        }



        public bool loadLoYMap(string filename, bool resetmap) 

        {

            LogLib.WriteLine("Entering EQMap.loadLoYMap(filename='"+filename+"')", LogLevel.Trace);



            if (resetmap == true)

            {

                eq.mobsTimers.ResetTimers();

                OnExitMap();

                ClearMap();

                eq.zoneMap.ClearMapStructures();

                MapCleared?.Invoke();

            }

            bool rc = eq.zoneMap.loadLoYMapInternal(filename);

            if (rc)
            {

                eq.zoneMap.OptimizeMap();

                eq.zoneMap.CalculateMapLinePens(); // pre-calculate all pen colors used for map drawing.

                //eq.NewZone = true;
                OnEnterMap();
            }



            LogLib.WriteLine("Exiting EQMap.loadLoYMap(), rc="+rc, LogLevel.Trace);

            return rc;

        }

    }

}