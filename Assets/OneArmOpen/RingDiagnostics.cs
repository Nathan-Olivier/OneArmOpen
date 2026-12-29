using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OneArmOpen
{
    // Optional connection readout (F3) and graphics presets.
    public sealed partial class RingGame
    {
        bool showMeters;
        float pingMs, guestPing, correction;
        int bytesIn, bytesOut, arrivals, expected, lastArrival;
        // Netcode and transport headers per message, measured with the lag relay.
        const int PacketOverhead=52;
        float meterStart, frameSum, frameWorst;
        int frameCount;
        string relayRegion="";
        readonly string[] meterText={ "", "", "", "", "" };

        void ResetMeters()
        {
            pingMs=correction=0;
            bytesIn=bytesOut=arrivals=expected=lastArrival=0;
            lastStamped=0;
        }

        void CountPing(double ms)
        {
            if(ms<0 || ms>5000) return;
            pingMs=pingMs<=0?(float)ms:Mathf.Lerp(pingMs,(float)ms,.05f);
        }

        // Both message kinds are numbered, so gaps show what never arrived.
        void CountArrival(int number)
        {
            if(number<=lastArrival) return;
            if(lastArrival>0 && number-lastArrival<200) { expected+=number-lastArrival; arrivals++; }
            lastArrival=number;
        }

        void Meters()
        {
            if(Keyboard.current!=null && Application.isFocused && Keyboard.current.f3Key.wasPressedThisFrame) ToggleMeters();
            float ms=Time.unscaledDeltaTime*1000;
            frameSum+=ms;
            frameWorst=Mathf.Max(frameWorst,ms);
            frameCount++;
            float span=Time.unscaledTime-meterStart;
            if(span<.5f) return;
            if(showMeters)
            {
                float average=frameSum/frameCount;
                bool online=network.IsListening;
                float ping=hosting?guestPing:pingMs;
                // Packets are only noticed once a frame. Take that spread out of the reading.
                float jitter=Mathf.Sqrt(Mathf.Max(0,jitterMs*jitterMs-.64f*average*average));
                float lost=expected>0?100f*(expected-arrivals)/expected:0;
                meterText[0]=Plain($"FPS  {1000/average:0}     FRAME  {average:0.0} ms     SLOWEST  {frameWorst:0.0} ms");
                meterText[1]=!online?"NOT CONNECTED":Plain($"PING  {ping:0} ms     ")+(hosting?"":Plain($"JITTER  {jitter:0} ms     "))+Plain($"LOST  {lost:0.0}%");
                meterText[2]=!online?"":Plain($"IN  {bytesIn/span/1000:0.0} kB/s     OUT  {bytesOut/span/1000:0.0} kB/s     {arrivals/span:0} updates/s");
                meterText[3]=!online?"":hosting?$"STEP  {hostTick}":
                    Plain($"STEP  {stateTick}     AHEAD  {(foreseeing?aheadTicks:0)}     FIX  {correction*100:0.0} cm");
                meterText[4]=practice?"PRACTICE":!online?"OFFLINE":(hosting?"HOST":"GUEST")+(usingRelay?"  /  RELAY  "+relayRegion:"  /  DIRECT");
                meterText[4]+="  /  SETTINGS "+SettingsCode();
            }
            meterStart=Time.unscaledTime;
            frameSum=frameWorst=correction=0;
            frameCount=bytesIn=bytesOut=arrivals=expected=0;
        }

        static string Plain(System.FormattableString text) => System.FormattableString.Invariant(text);

        void ToggleMeters()
        {
            showMeters=!showMeters;
            PlayerPrefs.SetInt("net.meters",showMeters?1:0);
        }

        void DrawMeters(float w,float h)
        {
            if(!showMeters || Event.current.type!=EventType.Repaint) return;
            var box=new Rect(w-326,phase==RingMatch.Stage.Draft?h-194:h-160,310,103);
            Fill(box,Panel);
            Fill(new Rect(box.x,box.y,3,box.height),Lime);
            for(int i=0;i<meterText.Length;i++)
                Text(new Rect(box.x+13,box.y+5+i*19,292,18),meterText[i],micro,i==0?Paper:Muted);
        }

        // ---- Graphics presets ----

        static readonly string[] GraphicsNames={ "Fast", "Balanced", "Sharp" };
        int graphics=1;
        RenderPipelineAsset originalPipeline;
        UniversalRenderPipelineAsset tunedPipeline;

        void LoadGraphics()
        {
            showMeters=PlayerPrefs.GetInt("net.meters",0)!=0;
            graphics=Mathf.Clamp(PlayerPrefs.GetInt("graphics.preset",1),0,GraphicsNames.Length-1);
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null) ApplyGraphics();
        }

        // Changes a copy, so the project's own render settings stay as authored.
        void ApplyGraphics()
        {
            RestoreGraphics();
            if(graphics==1) return;
            var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!source) return;
            originalPipeline=QualitySettings.renderPipeline;
            tunedPipeline=Instantiate(source);
            tunedPipeline.renderScale=graphics==0?.6f:1;
            tunedPipeline.msaaSampleCount=graphics==0?1:4;
            if(graphics==0) tunedPipeline.shadowDistance=0;
            QualitySettings.renderPipeline=tunedPipeline;
        }

        void RestoreGraphics()
        {
            if(!tunedPipeline) return;
            QualitySettings.renderPipeline=originalPipeline;
            Destroy(tunedPipeline);
            tunedPipeline=null;
        }
    }
}
