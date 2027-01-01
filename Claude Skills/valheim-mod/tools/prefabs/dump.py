import sys, bundle, pickle, os
C="AABB,AnimationClip,AnimationCurve,AnimationState,Array,Base,BitField,bitset,bool,char,ColorRGBA,Component,data,deque,double,dynamic_array,FastPropertyName,first,float,Font,GameObject,Generic Mono,GradientNEW,GUID,GUIStyle,int,list,long long,map,Matrix4x4f,MdFour,MonoBehaviour,MonoScript,m_ByteSize,m_Curve,m_EditorClassIdentifier,m_EditorHideFlags,m_Enabled,m_ExtensionPtr,m_GameObject,m_Index,m_IsArray,m_IsStatic,m_MetaFlag,m_Name,m_ObjectHideFlags,m_PrefabInternal,m_PrefabParentObject,m_Script,m_StaticEditorFlags,m_Type,m_Version,Object,pair,PPtr<Component>,PPtr<GameObject>,PPtr<Material>,PPtr<MonoBehaviour>,PPtr<MonoScript>,PPtr<Object>,PPtr<Prefab>,PPtr<Sprite>,PPtr<TextAsset>,PPtr<Texture>,PPtr<Texture2D>,PPtr<Transform>,Prefab,Quaternionf,Rectf,RectInt,RectOffset,second,set,short,size,SInt16,SInt32,SInt64,SInt8,staticvector,string,TextAsset,TextMesh,Texture,Texture2D,Transform,TypelessData,UInt16,UInt32,UInt64,UInt8,unsigned int,unsigned long long,unsigned short,vector,Vector2f,Vector3f,Vector4f,m_ScriptingClassIdentifier,Gradient,Type*,int2_storage,int3_storage,BoundsInt,m_CorrespondingSourceObject,m_PrefabInstance,m_PrefabAsset,FileSize,Hash128".split(',')
COMMON='\0'.join(C).encode()+b'\0'
def main():
    B="<Steam folder>/steamapps/common/Valheim/valheim_Data/StreamingAssets/SoftRef/Bundles/"
    fs=bundle.load(B+sys.argv[1]); print({k:len(v) for k,v in fs.items()})
    sf=bundle.SF(next(v for k,v in fs.items() if '.' not in k),COMMON); print(sf.uver,sf.tt,len(sf.objs),len(sf.types))
    out={};bad=0
    for p,(o,s,t) in sf.objs.items():
        try: out[p]=sf.read(p)
        except Exception as e:
            bad+=1; bad<4 and print(sf.types[t][0],repr(e))
    print('bad',bad); pickle.dump((out,sf.ext),open(sys.argv[1]+'.pkl','wb'))
if __name__=="__main__": main()
