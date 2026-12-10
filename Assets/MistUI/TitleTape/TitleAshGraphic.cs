using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    // One canvas graphic carries the scan bands. Its sibling draws the single dust system
    // into the same UI camera so the existing phosphor composite is applied exactly once.
    public sealed class TitleAshGraphic : MaskableGraphic
    {
        const int AtlasSize = 512;
        struct Band { public Rect pixels, uv; public int line, index; public bool tail; }
        readonly List<Band> bands = new List<Band>();
        readonly Rect[] screenRects = new Rect[3];
        readonly Vector4[] tiles = new Vector4[3];
        readonly List<Vector2> seeds = new List<Vector2>();
        readonly System.Random rng = new System.Random(417);
        readonly ParticleSystem.Particle[] live = new ParticleSystem.Particle[96];
        Texture2D atlas, chip;
        Material tear;
        Camera capture;
        ParticleSystem dust;
        TitleAshGraphic source;
        float clock = -1, nextBirth, previous;
        int emitted;
        bool tailBorn;
        public int Count => source ? source.seeds.Count : seeds.Count;
        public int BandCount => bands.Count;
        public override Texture mainTexture => source ? (Texture)chip : atlas;
        float Range(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());

        public void Prepare(Camera camera, TMP_Text[] titles, TitleAshGraphic dustLayer)
        {
            capture = camera;
            bands.Clear(); seeds.Clear();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var rt = camera.targetTexture;
            var old = RenderTexture.active;
            if (!atlas) atlas = new Texture2D(AtlasSize,AtlasSize,TextureFormat.RGBA32,false,true) { wrapMode=TextureWrapMode.Clamp };
            atlas.SetPixels32(new Color32[AtlasSize*AtlasSize]); // Transparent gutters when filtering near a tile edge.
            if (!tear) tear = new Material(Resources.Load<Shader>("TitleSignalTear"));
            material = tear;
            // Three packed rectangles use the actual visible TMP glyphs, not padded text boxes.
            // Native-resolution crops keep the original strokes sharp at 1080p.
            for (int i=0;i<3;i++)
            {
                var text=titles[i]; text.ForceMeshUpdate();
                Bounds b=text.textBounds;
                Vector2 lo=camera.WorldToScreenPoint(text.transform.TransformPoint(b.min));
                Vector2 hi=camera.WorldToScreenPoint(text.transform.TransformPoint(b.max));
                Rect area=Rect.MinMaxRect(Mathf.Floor(lo.x)-2, Mathf.Floor(lo.y)-2, Mathf.Ceil(hi.x)+2, Mathf.Ceil(hi.y)+2);
                screenRects[i]=area;
                int width=Mathf.Clamp((int)area.width,1,508), height=Mathf.Clamp((int)area.height,1,164);
                int bottom=2+i*170;
                var crop=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                try
                {
                    Graphics.Blit(rt,crop,new Vector2(area.width/rt.width,area.height/rt.height),new Vector2(area.x/rt.width,area.y/rt.height));
                    RenderTexture.active=crop;
                    atlas.ReadPixels(new Rect(0,0,width,height),2,bottom,false);
                }
                finally {RenderTexture.active=old;RenderTexture.ReleaseTemporary(crop);}
                tiles[i]=new Vector4(2,bottom,width,height)/AtlasSize;
                int index=0;
                for(float y=0;y<area.height;)
                {
                    float h=Mathf.Min(rng.Next(2,5),area.height-y);
                    Rect strip=new Rect(area.x,area.y+y,area.width,h);
                    Rect uv=new Rect(tiles[i].x,tiles[i].y+y/area.height*tiles[i].w,tiles[i].z,h/area.height*tiles[i].w);
                    bands.Add(new Band{pixels=strip,uv=uv,line=i,index=index++});
                    y+=h;
                }
                for(int k=0;k<(i==2?2:1);k++)
                {
                    float x=area.x+area.width*Range(.13f,.68f), y=area.y+area.height*Range(.22f,.78f);
                    bands.Add(new Band{pixels=new Rect(x,y,Mathf.Clamp(area.width*Range(.13f,.36f),14,55),1),uv=new Rect(tiles[i].x,tiles[i].y,.001f,.001f),line=i,index=k+17,tail=true});
                }
            }
            atlas.Apply(false); tear.SetVectorArray("_Tiles",tiles);
            ReadDustMask(); dustLayer.ConfigureDust(this);
            clock=0; SetAllDirty();
        }

        void ReadDustMask()
        {
            var filter=new Material(Resources.Load<Shader>("TitleEmissionMask"));
            var rt=RenderTexture.GetTemporary(AtlasSize,AtlasSize,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var old=RenderTexture.active;
            var read=new Texture2D(AtlasSize,AtlasSize,TextureFormat.RGBA32,false,true);
            try
            {
                Graphics.Blit(atlas,rt,filter); RenderTexture.active=rt;
                read.ReadPixels(new Rect(0,0,AtlasSize,AtlasSize),0,0,false);
                var values=read.GetPixels32(); var glyphs=atlas.GetPixels32();
                for(int i=0;i<3;i++)
                {
                    Vector4 tile=tiles[i]*AtlasSize;
                    for(int y=0;y<(int)tile.w;y++) for(int x=0;x<(int)tile.z;x++)
                    {
                        int pixel=((int)tile.y+y)*AtlasSize+(int)tile.x+x;
                        if(values[pixel].a<30 || glyphs[pixel].a<30) continue;
                        var unit=new Vector2((x+.5f)/tile.z,(y+.5f)/tile.w);
                        seeds.Add(screenRects[i].position+Vector2.Scale(unit,screenRects[i].size));
                    }
                }
                for(int i=0;i<seeds.Count;i++){int j=rng.Next(i,seeds.Count); var s=seeds[i];seeds[i]=seeds[j];seeds[j]=s;}
            }
            finally { RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt);Destroy(read);Destroy(filter); }
        }

        void ConfigureDust(TitleAshGraphic owner)
        {
            source=owner; capture=owner.capture;
            if (!dust)
            {
                var node=new GameObject("Title dust · simulation",typeof(ParticleSystem));
                node.transform.SetParent(transform,false);
                dust=node.GetComponent<ParticleSystem>(); dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                node.GetComponent<ParticleSystemRenderer>().enabled=false;
                var main=dust.main;main.playOnAwake=false;main.loop=false;main.maxParticles=live.Length;main.startSize3D=true;
                var emission=dust.emission;emission.enabled=false;
                chip=Resources.Load<Texture2D>("TitleDust32");
            }
            dust.Clear(); emitted=0;tailBorn=false;previous=0;nextBirth=.54f;clock=0;SetAllDirty();
        }

        public void SetTime(float seconds,int frame=0)
        {
            clock=seconds;
            if(seconds<0){if(dust)dust.Clear(); SetVerticesDirty();return;}
            if(!source){tear.SetFloat("_Elapsed",seconds);tear.SetFloat("_Frame",frame);return;}
            float delta=Mathf.Max(0,clock-previous);previous=clock;
            dust.Simulate(delta,false,false,false);
            if(clock<1.9f)
            {
                while(nextBirth<=clock && emitted<source.seeds.Count)
                {
                    Emit(source.seeds[emitted++], false);
                    nextBirth+=rng.Next(1,4)/60f;
                }
            }
            else if(!tailBorn)
            {
                dust.Clear();tailBorn=true;
                for(int i=0;i<8 && i<source.seeds.Count;i++) Emit(source.seeds[i],true);
            }
            SetVerticesDirty();
        }
        void Emit(Vector2 point,bool tail)
        {
            float sizeRoll=Range(0,1),colorRoll=Range(0,1);
            Vector3 size=tail||sizeRoll<.7f?Vector3.one:sizeRoll<.9f?new Vector3(2,3,1):new Vector3(4,8,1);
            Color32 col=colorRoll<.60f?new Color32(157,191,180,255):colorRoll<.85f?new Color32(111,138,132,255):new Color32(201,164,106,255);
            var p=new ParticleSystem.EmitParams{position=point,velocity=Vector3.up*(tail?18:Range(20,90)),startSize3D=size,rotation=Range(-25,25),startLifetime=tail?.3f:Range(.6f,2.4f),startColor=col};
            dust.Emit(p,1);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(clock<0 || !capture)return;
            if(!source)
            {
                foreach(var band in bands)
                {
                    var id=new Color32((byte)band.index,(byte)band.line,band.tail?(byte)255:(byte)0,255);
                    Quad(mesh,band.pixels,band.uv,id,0,band.pixels.center.y-screenRects[band.line].center.y);
                }
                return;
            }
            int total=dust.GetParticles(live);
            for(int i=0;i<total;i++)
            {
                var p=live[i];float age=p.startLifetime-p.remainingLifetime;
                float life=age/p.startLifetime;
                var col=p.startColor;
                float opacity=tailBorn?1-life:Mathf.Clamp01((1-life)/.7f)*Mathf.Clamp01((1.9f-clock)/.22f);
                col.a=(byte)(255*opacity);
                Vector2 pos=p.position;
                if(!tailBorn)
                {
                    // Curl of a smooth scalar field: dN/dy, -dN/dx. Lateral amplitude grows with rise.
                    float x=pos.x*.015f,y=pos.y*.015f+age*.65f;
                    Vector2 curl=new Vector2(Mathf.PerlinNoise(x,y+.08f)-Mathf.PerlinNoise(x,y-.08f),Mathf.PerlinNoise(x-.08f,y)-Mathf.PerlinNoise(x+.08f,y));
                    pos+=curl*(age*105);
                }
                Vector2 size=p.startSize3D;
                Quad(mesh,new Rect(pos-size*.5f,size),new Rect(0,0,1,1),col,p.rotation,0);
            }
        }
        void Quad(VertexHelper mesh,Rect box,Rect uv,Color32 color,float angle,float midOffset)
        {
            int start=mesh.currentVertCount;
            Quaternion rot=Quaternion.Euler(0,0,angle);
            for(int i=0;i<4;i++)
            {
                bool right=i>=2, top=i==1||i==2;
                Vector2 point=new Vector2(right?box.xMax:box.xMin,top?box.yMax:box.yMin);
                if(angle!=0) point=box.center+(Vector2)(rot*(point-box.center));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,point,capture,out var local);
                var v=UIVertex.simpleVert;v.position=local;v.color=color;
                v.uv0=new Vector4(right?uv.xMax:uv.xMin,top?uv.yMax:uv.yMin,(top?1:-1)*(box.height-1)*.5f,midOffset);
                mesh.AddVert(v);
            }
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
        protected override void OnDestroy(){if(atlas)Destroy(atlas);if(tear)Destroy(tear);base.OnDestroy();}
    }
}