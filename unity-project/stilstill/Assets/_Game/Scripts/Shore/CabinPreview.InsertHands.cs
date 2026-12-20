using UnityEngine;
using Unity.Collections;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Material handMaterial;
        Mesh thumbMesh;
        Vector3[] handRest, handPose, baseNormals, handNormals;
        float[] thumbWeights;
        float lastPull=-1, lastCurl=-1;
        float lastRoll;

        // The close-up sculpts share a skin palette. The UVs encode
        // crease shading across U and warm pads / nail beds along V.
        Mesh InsertHand(Transform parent,string model)
        {
            string sculptName=model=="FlintGrip" ? "Striker" : model;
            var source=Load<GameObject>("Art/Prologue/Characters/SM_Rye_"+sculptName+".obj");
            // Animate a private copy; never change the imported rest pose.
            var imported=source.GetComponentInChildren<MeshFilter>().sharedMesh;
            using var snapshot=Mesh.AcquireReadOnlyMeshData(imported);
            var data=snapshot[0];
            using var positions=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            using var normals=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            data.GetNormals(normals);
            using var uv=new NativeArray<Vector2>(data.vertexCount,Allocator.Temp);
            using var indices=new NativeArray<int>(data.GetSubMesh(0).indexCount,Allocator.Temp);
            data.GetVertices(positions);
            data.GetUVs(0,uv);
            data.GetIndices(indices,0);
            // The lighter sculpt already carries raised nail plates and compressed pads.
            if(model=="PrintGrip")
            {
                var sculpt=positions; // Writable alias; the using declaration owns the buffer.
                for (int i=0;i<positions.Length;i++)
                {
                    float v=uv[i].y;
                    float pad=SmoothStep(0,1,InverseLerp(.035f,.19f,v)) *
                              (1-SmoothStep(0,1,InverseLerp(.19f,.33f,v)));
                    float nail=SmoothStep(0,1,InverseLerp(.46f,.84f,v));
                    float crown=SmoothStep(0,1,InverseLerp(.38f,.87f,uv[i].x));
                    float cuticle=Exp(-Pow((v-.52f)*8,2));
                    float relief=(.00065f*nail-.00016f*cuticle)*crown-.00038f*pad*(1-crown);
                    sculpt[i] = positions[i] + normals[i]*relief;
                }
            }
            var mesh=look.Geometry(model);
            mesh.SetVertices(positions);
            mesh.SetUVs(0,uv);
            mesh.SetIndices(indices,MeshTopology.Triangles,0);
            mesh.SetNormals(normals);
            if (!handMaterial)
            {
                var swatches=new Texture2D(32,32,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
                owned.Add(swatches);
                Color skin=Color.Lerp(Color.Lerp(AccentWarm,HeroSecondary,.57f),TimberDark,.23f);
                for (int j=0;j<32;j++)
                for (int i=0;i<32;i++)
                {
                    float v=j/31f;
                    float u=i/31f;
                    var tone=Color.Lerp(skin,new Color(.79f,.43f,.32f),.43f*SmoothStep(0,1,v*3));
                    var nail=Color.Lerp(new Color(.83f,.595f,.50f),new Color(.925f,.79f,.665f),
                        SmoothStep(0,1,InverseLerp(.78f,.98f,v)));
                    float nailMask=SmoothStep(0,1,InverseLerp(.32f,.81f,v));
                    tone=Color.Lerp(tone,nail,nailMask*SmoothStep(0,1,InverseLerp(.23f,.69f,u)));
                    tone=Color.Lerp(tone,new Color(.61f,.31f,.24f),.19f*Exp(-Pow((v-.43f)*9,2)));
                    tone=Color.Lerp(new Color(.42f,.215f,.17f),tone,.34f+.66f*u);
                    tone*=.78f+.21f*u;
                    tone.a=1;
                    swatches.SetPixel(i,j,tone);
                }
                swatches.Apply(false,true);
                handMaterial=new Material(look.Lit(Color.white));
                owned.Add(handMaterial);
                handMaterial.SetTexture("_BaseMap",swatches);
                handMaterial.SetFloat("_Smoothness",.17f);
            }
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var finish=handMaterial;
            if(model=="FlintGrip")
            {
                // A little warm light through the pads keeps the shadow side out of blue-black.
                finish=new Material(handMaterial);
                owned.Add(finish);
                finish.EnableKeyword("_EMISSION");
                finish.SetTexture("_EmissionMap",handMaterial.GetTexture("_BaseMap"));
                finish.SetColor("_EmissionColor",new Color(.074f,.029f,.019f));
                finish.SetColor("_BaseColor",new Color(1,.933f,.895f));
            }
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            return mesh;
        }

        void HoldPrint() => InsertHand(grip,"PrintGrip");

        void HoldCase()
        {
            var hand=Child("Flint grip",Vector3.zero).transform;
            hand.SetParent(wetCase,false);
            thumbMesh=InsertHand(hand,"FlintGrip");
            thumbMesh.MarkDynamic();
            handRest=thumbMesh.vertices;
            // Seat the case in the palm. Keep the knuckles on the far edge and draw
            // the fingertips back round it, exposing the front instead of covering it.
            // The palm and thumb form one island; curled fingers overlap it in projection.
            // Identify the island by connectivity, not a cut through the thumb web.
            int[] island=new int[handRest.Length];
            var seams=new System.Collections.Generic.Dictionary<Vector3,int>();
            for(int i=0;i<island.Length;i++)
            {
                if(!seams.TryGetValue(handRest[i],out int first)) seams.Add(handRest[i],first=i);
                island[i]=first;
            }
            int Root(int n)
            {
                while(island[n]!=n) n=island[n]=island[island[n]];
                return n;
            }
            var faces=thumbMesh.triangles;
            for(int k=0;k<faces.Length;k+=3)
            {
                island[Root(faces[k+1])]=Root(faces[k]);
                island[Root(faces[k+2])]=Root(faces[k]);
            }
            // Unity can split islands along import seams. Only move islands that
            // wrap the left edge of the reservoir, never isolated pieces of the palm.
            var fingers=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<handRest.Length;i++)
                if(handRest[i].x>.003f && handRest[i].z<-.004f) fingers.Add(Root(i));
            baseNormals=thumbMesh.normals;
            for(int i=0;i<handRest.Length;i++)
            {
                if(!fingers.Contains(Root(i))) continue;
                var p=handRest[i];
                float curl=SmoothStep(0,1,InverseLerp(.014f,-.032f,p.x));
                float under=SmoothStep(0,1,InverseLerp(.002f,-.017f,p.y));
                p.x+=curl*Lerp(.018f,.008f,under);
                p.y-=.003f*under;
                handRest[i]=p;
            }
            thumbMesh.vertices=handRest;
            thumbMesh.RecalculateNormals();
            var curled=thumbMesh.normals;
            for(int i=0;i<handRest.Length;i++) if(fingers.Contains(Root(i))) baseNormals[i]=curled[i];
            handPose=(Vector3[])handRest.Clone();
            handNormals=(Vector3[])baseNormals.Clone();
            thumbWeights=new float[handRest.Length];
            for(int i=0;i<handRest.Length;i++)
            {
                var p=handRest[i];
                if(fingers.Contains(Root(i))) continue;
                float radial=SmoothStep(0,1,InverseLerp(.009f,-.006f,p.z));
                float hinge=SmoothStep(0,1,InverseLerp(.004f,.051f,p.y));
                thumbWeights[i]=hinge*Max(radial,SmoothStep(0,1,InverseLerp(.039f,.055f,p.y)));
            }
            lastPull=-1;
            Strike(0,0);
        }

        void Strike(float pull,float roll,float tuck=0)
        {
            if (pull==0 && lastPull==0 && lastCurl==tuck && lastRoll==roll) return;
            lastRoll=roll;
            lastCurl=tuck;
            lastPull=pull;
            // The outside of the wheel is negative X in the mirrored case. Roll
            // down that arc, then release outwards rather than back over the wick.
            float lift=1-pull;
            float angle=(10+65*roll)*Deg2Rad;
            var pad=new Vector3(-.0065f,.068f,0);
            float reach=.016f-.002f*roll;
            var contact=steel.localPosition+new Vector3(-Sin(angle),Cos(angle),0)*reach;
            contact+=lift*Vector3.Lerp(new(.005f,.009f,-.004f),new(-.001f,-.004f,-.008f),roll);
            var slide=contact-pad;
            for (int i=0;i<handPose.Length;i++)
            {
                if(thumbWeights[i]<=0) continue;
                var v=handRest[i];
                // Move whole cross-sections together so flexion does not pinch the web.
                float height=InverseLerp(.003f,.057f,v.y);
                float flex=SmoothStep(0,1,height);
                float weightOfPad=Min(thumbWeights[i],flex);
                handPose[i]=v+slide*weightOfPad;
                handNormals[i]=baseNormals[i];
                // The pad first hooks the near lip, then drops past the wheel on the
                // camera side. Clear the metal before folding toward the palm.
                if(tuck>0)
                {
                    float weight=thumbWeights[i]*SmoothStep(0,1,InverseLerp(.014f,.071f,v.y));
                    var tuckPose=v+new Vector3(-.022f,-.013f,-.010f)*weight;
                    tuckPose.z=Min(tuckPose.z,Lerp(v.z,-.0094f,weight));
                    handPose[i]=Vector3.Lerp(handPose[i],tuckPose,tuck);
                    handPose[i].z-=.009f*weight*Sin(PI*tuck);
                    handNormals[i]=Vector3.Slerp(handNormals[i],baseNormals[i],tuck);
                }
            }
            thumbMesh.vertices=handPose;
            thumbMesh.normals=handNormals;
        }
    }
}