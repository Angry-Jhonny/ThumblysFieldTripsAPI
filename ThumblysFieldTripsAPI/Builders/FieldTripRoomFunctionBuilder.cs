
using HarmonyLib;
using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.Components;
using MTM101BaldAPI.Components.Animation;
using MTM101BaldAPI.Reflection;
using MTM101BaldAPI.Registers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ThumblysFieldTripsAPI.Extentions;
using ThumblysFieldTripsAPI.Helpers;
using ThumblysFieldTripsAPI.Patches;
using UnityEngine;
using UnityEngine.Events;
using static UnityEngine.Experimental.Rendering.RayTracingAccelerationStructure;

namespace ThumblysFieldTripsAPI.Builders
{
    public class FieldTripRoomFunctionBuilder
    {
        private GameObject _Gameobject = null;

        private Vector3 _IntroPosition = Vector3.zero;
        private SoundObject _IntroAudio = null;

        private Vector3 _busPos = Vector3.zero;
        private Direction _busDirection = Direction.North;
        private BusSettings _busSettings = new BusSettings();

        private List<MinigameSettings> _MinigamesToAdd = new List<MinigameSettings>();
        private List<MinigameSettings> _TutorialsToAdd = new List<MinigameSettings>();
        private SpriteAnimation _TutorBaldiTalkAnim;
        private List<GameObject> _ObjectsToAdd = new List<GameObject>();
        private List<GameObject> _ObjectsToToggle = new List<GameObject>();

        private FieldTripLoot _loot = new FieldTripLoot()
        {
            potentialItems = new List<WeightedItemObject>(),
            guaranteedItems = new List<ItemObject>()
        };
        private float _PickupLimit = 3;
        private float _PickupCount = 8;
        private Vector3 _PitstopItmOffset = new Vector3(125, 0, -240);

        private TimeScaleModifier _timescale = new TimeScaleModifier(0f, 0f, 0f);

        private static readonly FieldInfo _potentialItems = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "potentialItems");
        private static readonly FieldInfo _guaranteedItems = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "guaranteedItems");
        private static readonly FieldInfo _objectBase = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "objectBase");
        private static readonly FieldInfo _objectToToggleAfterMinigame = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "objectToToggleAfterMinigame");
        private static readonly FieldInfo _introAudioManager = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "introAudioManager");
        private static readonly FieldInfo _audIntro = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "audIntro");
        private static readonly FieldInfo _itemCount = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "itemCount");
        private static readonly FieldInfo _itemLimit = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "itemLimit");
        private static readonly FieldInfo _pickupsToPitOffset = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "pickupsToPitOffset");
        private static readonly FieldInfo _minigameTimeScale = AccessTools.Field(typeof(FieldTripBaseRoomFunction), "minigameTimeScale");

        private static readonly FieldInfo _soundOnStart = AccessTools.Field(typeof(AudioManager), "soundOnStart");

        /// <summary>
        /// Builds the FieldTripBaseRoomFunction.
        /// </summary>
        public FieldTripBaseRoomFunction Build()
        {
            FieldTripBaseRoomFunction Function = _Gameobject.AddComponent<FieldTripBaseRoomFunction>();

            GameObject objectBase = new GameObject("ObjectBase");
            objectBase.transform.SetParent(_Gameobject.transform, objectBase.transform);

            Transform bus = Object.Instantiate(FieldTripsAPI.assetMan.Get<Transform>("Bus"), objectBase.transform);
            bus.localPosition = _busPos;
            bus.localRotation = _busDirection.ToRotation();
            Transform busOccupied = Object.Instantiate(FieldTripsAPI.assetMan.Get<Transform>("BusOccupied"), objectBase.transform);
            busOccupied.localPosition = bus.localPosition;
            busOccupied.localRotation = bus.rotation;
            Transform exitTrigger = Object.Instantiate(FieldTripsAPI.assetMan.Get<Transform>("ExitTrigger"), bus);
            exitTrigger.localPosition = new Vector3(6, 5, 0) + _busSettings.busTriggerOffset;
            exitTrigger.localRotation = Quaternion.Euler(0, 180, 0);
            exitTrigger.SetParent(objectBase.transform, true);

            if (_busSettings.busMaterial != null)
            {
                foreach (MeshRenderer _meshrender in bus.GetComponentsInChildren<MeshRenderer>(true))
                {
                    _meshrender.transform.localPosition += _busSettings.busOffset;
                    _meshrender.transform.localScale = _meshrender.gameObject.name == "Bus_1" ? new Vector3(
                        _busSettings.busSize.x,
                        _busSettings.busSize.y,
                        _busSettings.busSize.z)
                        : _busSettings.busSize;
                    _meshrender.material = _busSettings.busMaterial;
                }
                foreach (MeshRenderer _meshrender in busOccupied.GetComponentsInChildren<MeshRenderer>(true))
                {
                    _meshrender.transform.localPosition += _busSettings.busOffset;
                    _meshrender.transform.localScale = _meshrender.gameObject.name == "Bus_1" ? new Vector3(
                        _busSettings.busSize.x,
                        _busSettings.busSize.y,
                        _busSettings.busSize.z)
                        : _busSettings.busSize;
                    _meshrender.material = _busSettings.busMaterialOccupied != null ? _busSettings.busMaterialOccupied : _busSettings.busMaterial;
                }
            }
            if (_busSettings.busSound != null) { _soundOnStart.SetValue(bus.GetComponent<PropagatedAudioManager>(), new SoundObject[] { _busSettings.busSound }); }

            foreach (GameObject obj in _ObjectsToToggle)
            {
                obj.transform.SetParent(objectBase.transform, true);
            }
            _ObjectsToToggle.Add(bus.gameObject);
            _ObjectsToToggle.Add(busOccupied.gameObject);

            int i = 1;
            foreach (MinigameSettings minigame in _MinigamesToAdd)
            {
                GameObject Trigger = Object.Instantiate(FieldTripsAPI.assetMan.Get<GameObject>("MinigameTrigger"), objectBase.transform);
                _ObjectsToToggle.Add(Trigger);
                Trigger.transform.position = minigame.TriggerPosition;
                Trigger.GetComponent<CapsuleCollider>().radius = minigame.TriggerRadius;
                Trigger.GetComponent<CapsuleCollider>().height = minigame.TriggerHeight;
                Trigger.name = "Minigame" + i + "Trigger";

                Object.Destroy(Trigger.GetComponent<ClickableEventTrigger>());
                MinigameStartClickable newTrigger = Trigger.AddComponent<MinigameStartClickable>();
                newTrigger.roomFunction = Function;
                newTrigger.minigame = minigame.minigame;
                i++;
            }

            i = 1;
            foreach (MinigameSettings tutorial in _TutorialsToAdd)
            {
                GameObject Trigger = Object.Instantiate(FieldTripsAPI.assetMan.Get<GameObject>("MinigameTutorialTrigger"), objectBase.transform);
                _ObjectsToToggle.Add(Trigger);
                Trigger.transform.position = tutorial.TriggerPosition;
                Trigger.name = "Minigame" + i + "Tutorial";
                Trigger.GetComponentInChildren<SpriteRenderer>().sprite = _TutorBaldiTalkAnim.frames[0].value;

                Object.Destroy(Trigger.GetComponent<ClickableEventTrigger>());
                MinigameStartClickable newTrigger = Trigger.AddComponent<MinigameStartClickable>();
                newTrigger.roomFunction = Function;
                newTrigger.minigame = tutorial.minigame;
                i++;
            }

            GameObject IntroBaldi = Object.Instantiate(FieldTripsAPI.assetMan.Get<GameObject>("IntroBaldi"), objectBase.transform);
            IntroBaldi.name = FieldTripsAPI.assetMan.Get<GameObject>("IntroBaldi").name;
            IntroBaldi.transform.position = _IntroPosition;
            _introAudioManager.SetValue(Function, IntroBaldi.GetComponent<AudioManager>());
            _audIntro.SetValue(Function, _IntroAudio);
            _ObjectsToToggle.Add(IntroBaldi.gameObject);
            FakeAnimatorSimple fakeAnimator = IntroBaldi.gameObject.AddFakeAnimatorComponent<FakeAnimatorSimple>();
            CustomSpriteRendererAnimator animator = fakeAnimator.gameObject.AddComponent<CustomSpriteRendererAnimator>();
            animator.renderer = fakeAnimator.GetComponent<SpriteRenderer>();
            animator.AddAnimation("CampIntro", _TutorBaldiTalkAnim);
            fakeAnimator.simpleAnimator = animator;

            _objectBase.SetValue(Function, objectBase.transform);
            _objectToToggleAfterMinigame.SetValue(Function, _ObjectsToToggle.ToArray());
            _potentialItems.SetValue(Function, _loot.potentialItems.ToArray());
            _guaranteedItems.SetValue(Function, _loot.guaranteedItems.ToList());
            _itemCount.SetValue(Function, _PickupCount);
            _itemLimit.SetValue(Function, _PickupLimit);
            _pickupsToPitOffset.SetValue(Function, _PitstopItmOffset);
            _minigameTimeScale.SetValue(Function, _timescale);

            return Function;
        }

        /// <summary>
        /// Gives the Object the baseObjects and the RoomFunction.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetFunctionGameobject(GameObject gameObject)
        {
            _Gameobject = gameObject;
            return this;
        }

        /// <summary>
        /// Sets the position and rotation of the bus (on the X and Z axis).
        /// </summary>
        public FieldTripRoomFunctionBuilder SetBusTransform(Vector3 busPosition, Direction direction)
        {
            _busPos = busPosition;
            _busDirection = direction;
            return this;
        }

        /// <summary>
        /// Set the introduction baldi spawn location and audio.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetIntroTutor(Vector3 baldiPosition, SoundObject introAudio)
        {
            _IntroPosition = baldiPosition;
            _IntroAudio = introAudio;
            return this;
        }

        /// <summary>
        /// Sets the timescale when a minigame is Initialized.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetTimescale(TimeScaleModifier timescale)
        {
            _timescale = timescale;
            return this;
        }

        /// <summary>
        /// Creates a trigger for the minigame and sets it up.
        /// </summary>
        public FieldTripRoomFunctionBuilder AddMinigameTrigger(MinigameSettings minigame)
        {
            _MinigamesToAdd.Add(minigame);
            return this;
        }

        /// <summary>
        /// Creates a baldi that will explain the given tutorial.
        /// </summary>
        public FieldTripRoomFunctionBuilder AddMinigameTutorialBaldi(MinigameTutorial tutorial, Vector3 baldiPosition)
        {
            _TutorialsToAdd.Add(new MinigameSettings(tutorial.GetComponent<MinigameBase>(), baldiPosition));
            return this;
        }

        /// <summary>
        /// Set the tutor baldi sprites.
        /// </summary>
        [System.Obsolete("This function only sets the idle sprite, use SetTutorBaldiSprites")]
        public FieldTripRoomFunctionBuilder SetTutorialBaldiSprite(Sprite baldiSprite)
        {
            _TutorBaldiTalkAnim = new SpriteAnimation(new Sprite[] { baldiSprite }, 1);
            return this;
        }

        /// <summary>
        /// Set the tutor and tutorial baldi talk animation.
        /// For the tutorial baldi it will use the first frame in the SpriteAnimation
        /// </summary>
        public FieldTripRoomFunctionBuilder SetTutorBaldiAnimation(SpriteAnimation talkAnim)
        {
            _TutorBaldiTalkAnim = talkAnim;
            return this;
        }

        /// <summary>
        /// Sets the field trip loot table.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetLootTable(FieldTripLoot loot)
        {
            _loot = loot;
            return this;
        }

        /// <summary>
        /// Sets the Loot items Settings.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetItemSettings(int ItemCount = 8, int PickupLimit = 3)
        {
            
            return this;
        }

        /// <summary>
        /// Sets the pitstop Items offset.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetPitstopItemOffset(Vector3 offset)
        {
            
            return this;
        }

        /// <summary>
        /// Adds an object to disable or enable when you beat a minigame.
        /// </summary>
        public FieldTripRoomFunctionBuilder AddObjectToToggle(GameObject gameObject)
        {
            _ObjectsToToggle.Add(gameObject);
            return this;
        }

        /// <summary>
        /// Sets a custom appearance for the entrance bus.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetEntranceBus(Material mat, Material occupiedMat) => SetEntranceBus(mat, occupiedMat, null);

        /// <summary>
        /// Sets a custom appearance and sound for the entrance bus.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetEntranceBus(Material mat, Material occupiedMat, SoundObject sound) => SetEntranceBus(mat, occupiedMat, sound, Vector3.zero);


        /// <summary>
        /// Sets a custom appearance and sound for the entrance bus.
        /// </summary>
        public FieldTripRoomFunctionBuilder SetEntranceBus(Material mat, Material occupiedMat, SoundObject sound, Vector3 triggerOffset)
        {
            _busSettings.busMaterial = mat;
            _busSettings.busMaterialOccupied = occupiedMat;
            _busSettings.busSound = sound;
            _busSettings.busTriggerOffset = triggerOffset;
            return this;
        }
    }

    public struct MinigameSettings
    {
        public Vector3 TriggerPosition;
        public float TriggerRadius;
        public float TriggerHeight;

        public MinigameBase minigame;

        public MinigameSettings(MinigameBase minigame, Vector3 position, float Radius = 4, float Height = 10)
        {
            TriggerRadius = Radius;
            TriggerHeight = Height;
            TriggerPosition = position;
            this.minigame = minigame;
        }
    }
}
