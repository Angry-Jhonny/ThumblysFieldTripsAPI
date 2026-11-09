using System;
using UnityEngine;

namespace ThumblysFieldTripsAPI.Extentions
{
    public class ExtendedFieldTripObject : FieldTripObject
    {
        public BusSettings busSettings = new BusSettings();
    }

    [Serializable]
    public class BusSettings
    {
        public Material busMaterial;
        public Material busMaterialOccupied;
        public SoundObject busSound;
        public Vector3 busSize = new Vector3(35, 17.5f, 1);
        public Vector3 busOffset = Vector3.zero;
        public Vector3 busTriggerOffset = Vector3.zero;
    }
}
