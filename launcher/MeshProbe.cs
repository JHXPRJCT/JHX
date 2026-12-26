using System;
using System.Runtime.InteropServices;
partial class JHX {
 [DllImport("d3d12.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int D3D12CreateDevice(IntPtr adapter,uint level,ref Guid iid,out IntPtr device);
 [StructLayout(LayoutKind.Sequential)] struct FeatureData { public int first,second,third; }
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int QueryFeature(IntPtr device,int feature,ref FeatureData data,uint bytes);
 // Run on demand only. The launcher's system D3D12 runtime may differ from the game's.
 string MeshReport(){
  string unknown=T("Sorgulanamadı","Unknown");
  IntPtr factory=IntPtr.Zero;
  try {
   Guid id=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
   if(!adapterLuid.HasValue||CreateDXGIFactory1(ref id,out factory)!=0)return unknown;
   var next=Method<EnumAdapter>(factory,12);
   for(uint i=0;i<32;i++){
    IntPtr a,dev=IntPtr.Zero;
    if(next(factory,i,out a)!=0)break;
    try {
     Desc d;
     if(Method<GetDesc>(a,10)(a,out d)!=0||d.luid!=adapterLuid.Value)continue;
     Guid iid=new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
     if(D3D12CreateDevice(a,0xc000,ref iid,out dev)<0)return d.name+" · D3D12 FL12.0 · "+unknown;
     var query=Method<QueryFeature>(dev,13);
     var mesh=new FeatureData();var sm=new FeatureData{first=0x66};
     var barriers=new FeatureData();var dxr=new FeatureData();
     Func<int,bool,string> result=(hr,ok)=>hr<0?unknown:ok?T("Var","Yes"):T("Yok","No");
     var meshHr=query(dev,32,ref mesh,8);
     var smHr=query(dev,7,ref sm,4);
     var dxrHr=query(dev,27,ref dxr,12);
     var help="";
     if((meshHr>=0&&mesh.first==0)||(smHr>=0&&sm.first<0x66))
      help+=T("\nMesh uyumluluğu için Performans → Shader ve CPU bölümündeki deneysel seçeneği deneyebilirsin.","\nFor mesh compatibility try the experimental option under Performance → Shaders and CPU.");
     if(d.name.IndexOf("GTX",StringComparison.OrdinalIgnoreCase)>=0)
      help+=T("\nGTX için FSR ölçekleme kullanılabilir. Yerleşik DLSS, RTX gerektirir.","\nGTX can use FSR upscaling. Native DLSS requires RTX.");
     return d.name+"\nMesh Shader · "+result(meshHr,mesh.first>0)
      +"\nShader Model 6.6 · "+result(smHr,sm.first>=0x66)
      +"\nEnhanced Barriers · "+result(query(dev,41,ref barriers,12),barriers.second!=0)
      +"\nDXR 1.1 · "+result(dxrHr,dxr.third>=11)
      +"\n"+T("Mesh uyumluluğu · ","Mesh compatibility · ")+(v["MESH_COMPAT"]=="1"?T("Deneysel","Experimental"):T("Kapalı","Off"))+help
      +"\n\n"+T("Windows sürücü sorgusudur. Oyun uyumluluğunu garanti etmez.","Windows driver query only. Game compatibility is not guaranteed.");
    } finally {if(dev!=IntPtr.Zero)Marshal.Release(dev);Marshal.Release(a);}
   }
  } catch(ExternalException){}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  finally {if(factory!=IntPtr.Zero)Marshal.Release(factory);}
  return unknown;
 }
}
