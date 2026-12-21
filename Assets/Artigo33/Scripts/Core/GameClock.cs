using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Artigo33
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent, RequireComponent(typeof(Light))]
    public sealed class GameClock : MonoBehaviour
    {
        static readonly DateTime StartDate = new DateTime(2026, 12, 19);
        public static GameClock Instance { get; private set; }
        public static DateTime Now => Instance ? Instance.date.AddSeconds(Instance.seconds) : StartDate.AddHours(8);

        [SerializeField, Min(.1f)] float realMinutesPerDay = 60;
        [SerializeField] bool manual;
        [SerializeField, Range(0,23)] int hour = 8;
        [SerializeField, Range(0,59)] int minute;

        DateTime date = StartDate;
        double seconds;
        double serverSeconds, sampledAt, serverRate;
        bool online;

        internal void Synchronize(double elapsed, double dayMinutes)
        {
            if (dayMinutes <= 0 || elapsed < 0) return;
            serverSeconds = elapsed;
            sampledAt = Time.realtimeSinceStartupAsDouble;
            serverRate = 1440d/dayMinutes;
            online = true;
            Update();
        }
        int displayedMinute = -1;
        Light sun, previousSun;
        Material originalSky, sky;
        Quaternion initialRotation;
        Color initialColor, ambientSky, equator, ground;
        float intensity, reflection, yaw;
        AmbientMode ambientMode;

        void OnEnable()
        {
            Instance = this;
            sun = GetComponent<Light>();
            initialRotation = transform.rotation;
            yaw = transform.eulerAngles.y;
            intensity = sun.intensity;
            initialColor = sun.color;
            previousSun = RenderSettings.sun;
            RenderSettings.sun = sun;
            originalSky = RenderSettings.skybox;
            if (originalSky && originalSky.HasProperty("_Exposure"))
                RenderSettings.skybox = sky = new Material(originalSky);
            ambientMode = RenderSettings.ambientMode;
            ambientSky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            reflection = RenderSettings.reflectionIntensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            SetTime(hour, minute);
        }

        public void SetTime(int hours, int minutes)
        {
            if (online) return;
            hour = Mathf.Clamp(hours,0,23);
            minute = Mathf.Clamp(minutes,0,59);
            displayedMinute = hour * 60 + minute;
            seconds = displayedMinute * 60;
            Illuminate();
        }

        void Update()
        {
            if (online)
            {
                double elapsed = serverSeconds + (Time.realtimeSinceStartupAsDouble-sampledAt)*serverRate;
                date = StartDate.AddDays(Math.Floor(elapsed/86400));
                seconds = elapsed % 86400;
            }
            else
            {
                if (hour * 60 + minute != displayedMinute) SetTime(hour,minute);
                if (manual) return;
                seconds += Time.unscaledDeltaTime * 1440.0 / Mathf.Max(.1f,realMinutesPerDay);
            }
            if (seconds >= 86400)
            {
                date = date.AddDays(Math.Floor(seconds / 86400));
                seconds %= 86400;
            }
            displayedMinute = (int)(seconds / 60);
            hour = displayedMinute / 60;
            minute = displayedMinute % 60;
            Illuminate();
        }

        void Illuminate()
        {
            float angle = (float)(seconds / 240) - 90f;
            transform.rotation = Quaternion.Euler(angle,yaw,0);
            float elevation = Mathf.Sin(angle * Mathf.Deg2Rad);
            float daylight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.22f,.32f,elevation));
            float noon = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.55f,elevation));
            var warm = new Color(1f,.48f,.23f);
            sun.color = Color.Lerp(warm,initialColor,noon);
            sun.intensity = intensity * Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.52f,elevation));
            var horizon = Color.Lerp(warm,new Color(.73f,.83f,1f),noon);
            var light = Color.Lerp(new Color(.055f,.08f,.16f),horizon,daylight);
            RenderSettings.ambientSkyColor = light;
            RenderSettings.ambientEquatorColor = light * .58f;
            RenderSettings.ambientGroundColor = light * .28f;
            RenderSettings.reflectionIntensity = reflection * Mathf.Lerp(.1f,1f,daylight);
            if (!sky) return;
            sky.SetFloat("_Exposure",Mathf.Lerp(.045f,1.3f,daylight));
            if (sky.HasProperty("_SkyTint"))
                sky.SetColor("_SkyTint",Color.Lerp(new Color(.24f,.32f,.52f),Color.gray,daylight));
        }

        void OnDisable()
        {
            if (Instance != this) return;
            Instance = null;
            transform.rotation = initialRotation;
            sun.intensity = intensity;
            sun.color = initialColor;
            RenderSettings.sun = previousSun;
            RenderSettings.skybox = originalSky;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.reflectionIntensity = reflection;
            if (sky) Destroy(sky);
        }
    }
}
