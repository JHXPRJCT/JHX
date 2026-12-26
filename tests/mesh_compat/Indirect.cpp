#include <d3d12.h>
#include <d3dcompiler.h>
#include <wrl/client.h>
#include <cassert>
#include <cstdio>
#include <cstring>
#include <utility>
#include <d3d12sdklayers.h>
extern "C" {
__declspec(dllexport) extern const UINT D3D12SDKVersion=620;
__declspec(dllexport) const char* D3D12SDKPath=".\\D3D12\\";
}
using Microsoft::WRL::ComPtr;
using U=UINT;
void check(HRESULT hr){ if(FAILED(hr)){printf("HRESULT %08lx\n",hr);exit(1);} }
int wmain(int argc,wchar_t** argv){
 setvbuf(stdout,nullptr,_IONBF,0);
 assert(argc==2);
 ComPtr<ID3D12Debug> debug;
 HRESULT debugResult=D3D12GetDebugInterface(IID_PPV_ARGS(&debug));
 if(debugResult==DXGI_ERROR_SDK_COMPONENT_MISSING) puts("Debug layer unavailable (887a002d), readback only");
 else {check(debugResult);debug->EnableDebugLayer();}
 ComPtr<ID3D12Device> d;
 check(D3D12CreateDevice(nullptr,D3D_FEATURE_LEVEL_12_0,IID_PPV_ARGS(&d)));
 auto id=d->GetAdapterLuid();
 printf("LUID %08lx:%08lx\n",id.HighPart,id.LowPart);
 ComPtr<ID3DBlob> code,blob,err;
 check(D3DCompileFromFile(argv[1],nullptr,nullptr,"main","cs_5_1",0,0,&code,&err));
 D3D12_ROOT_PARAMETER r[5]={};
 r[0].ParameterType=D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;r[0].Constants={0,0,6};
 for(U i=1;i<5;i++){
  r[i].ParameterType=i<3?D3D12_ROOT_PARAMETER_TYPE_SRV:D3D12_ROOT_PARAMETER_TYPE_UAV;
  r[i].Descriptor={(i-1)%2,0};
 }
 D3D12_ROOT_SIGNATURE_DESC desc={5,r,0,nullptr,D3D12_ROOT_SIGNATURE_FLAG_NONE};
 check(D3D12SerializeRootSignature(&desc,D3D_ROOT_SIGNATURE_VERSION_1,&blob,&err));
 ComPtr<ID3D12RootSignature> root;
 check(d->CreateRootSignature(0,blob->GetBufferPointer(),blob->GetBufferSize(),IID_PPV_ARGS(&root)));
 D3D12_COMPUTE_PIPELINE_STATE_DESC pd={};pd.pRootSignature=root.Get();
 pd.CS={code->GetBufferPointer(),code->GetBufferSize()};
 ComPtr<ID3D12PipelineState> pso;
 check(d->CreateComputePipelineState(&pd,IID_PPV_ARGS(&pso)));
 auto buffer=[&](D3D12_HEAP_TYPE type,D3D12_RESOURCE_STATES state){
  D3D12_HEAP_PROPERTIES h={};h.Type=type;h.CreationNodeMask=h.VisibleNodeMask=1;
  D3D12_RESOURCE_DESC b={};b.Dimension=D3D12_RESOURCE_DIMENSION_BUFFER;b.Width=4096;b.Height=b.SampleDesc.Count=1;b.DepthOrArraySize=b.MipLevels=1;
  b.Layout=D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
  if(type==D3D12_HEAP_TYPE_DEFAULT)b.Flags=D3D12_RESOURCE_FLAG_ALLOW_UNORDERED_ACCESS;
  ComPtr<ID3D12Resource> out;
  check(d->CreateCommittedResource(&h,D3D12_HEAP_FLAG_NONE,&b,state,nullptr,IID_PPV_ARGS(&out)));return out;
 };
 auto src=buffer(D3D12_HEAP_TYPE_UPLOAD,D3D12_RESOURCE_STATE_GENERIC_READ);
 auto dst=buffer(D3D12_HEAP_TYPE_DEFAULT,D3D12_RESOURCE_STATE_COMMON);
 auto cpu=buffer(D3D12_HEAP_TYPE_READBACK,D3D12_RESOURCE_STATE_COPY_DEST);
 D3D12_COMMAND_QUEUE_DESC qd={};
 ComPtr<ID3D12CommandQueue> q;check(d->CreateCommandQueue(&qd,IID_PPV_ARGS(&q)));
 ComPtr<ID3D12CommandAllocator> a;check(d->CreateCommandAllocator(qd.Type,IID_PPV_ARGS(&a)));
 ComPtr<ID3D12GraphicsCommandList> l;
 check(d->CreateCommandList(0,qd.Type,a.Get(),pso.Get(),IID_PPV_ARGS(&l)));
 ComPtr<ID3D12Fence> f;check(d->CreateFence(0,D3D12_FENCE_FLAG_NONE,IID_PPV_ARGS(&f)));
 HANDLE event=CreateEvent(nullptr,FALSE,FALSE,nullptr);assert(event);
 U *in;check(src->Map(0,nullptr,(void**)&in));memset(in,0,4096);
 for(U i=0;i<65;i++){in[4+i*5]=i+1;in[5+i*5]=in[6+i*5]=1;}
 in[4]=0;in[9]=65536;in[15]=2;in[21]=0;in[24]=65535;
 src->Unmap(0,nullptr);
 U constants[]={10,20,65,16,(9u<<17)|(65535u<<1)|1,8};
 D3D12_RESOURCE_BARRIER begin={};begin.Transition={dst.Get(),0,D3D12_RESOURCE_STATE_COMMON,D3D12_RESOURCE_STATE_UNORDERED_ACCESS};
 l->ResourceBarrier(1,&begin);
 l->SetComputeRootSignature(root.Get());l->SetComputeRoot32BitConstants(0,6,constants,0);
 for(U i=1;i<3;i++)l->SetComputeRootShaderResourceView(i,src->GetGPUVirtualAddress());
 l->SetComputeRootUnorderedAccessView(3,dst->GetGPUVirtualAddress()+28);
 l->SetComputeRootUnorderedAccessView(4,dst->GetGPUVirtualAddress()+3000);
 l->Dispatch(2,1,1);
 constants[4]&=~1u;
 l->SetComputeRoot32BitConstants(0,6,constants,0);
 l->SetComputeRootUnorderedAccessView(3,dst->GetGPUVirtualAddress()+2048);
 l->Dispatch(2,1,1);
 D3D12_RESOURCE_BARRIER b={};b.Transition={dst.Get(),0,D3D12_RESOURCE_STATE_UNORDERED_ACCESS,D3D12_RESOURCE_STATE_COPY_SOURCE};
 l->ResourceBarrier(1,&b);l->CopyResource(cpu.Get(),dst.Get());
 b.Transition.StateBefore=D3D12_RESOURCE_STATE_COPY_SOURCE;b.Transition.StateAfter=D3D12_RESOURCE_STATE_COMMON;l->ResourceBarrier(1,&b);
 check(l->Close());ID3D12CommandList* lists[]={l.Get()};
 U counts[]={0,6,~0u};
 for(U run=0;run<3;run++){
  check(src->Map(0,nullptr,(void**)&in));in[2]=counts[run];src->Unmap(0,nullptr);
  q->ExecuteCommandLists(1,lists);check(q->Signal(f.Get(),run+1));
  check(f->SetEventOnCompletion(run+1,event));assert(WaitForSingleObject(event,10000)==WAIT_OBJECT_0);
  U* out;check(cpu->Map(0,nullptr,(void**)&out));
  for(U i=0;i<65;i++){
   U n=i>=counts[run]||i<4?0:i==4?65535:i+1;
   U expected[]={n,1,1,n*9,1,0,0};
   assert(!memcmp(out+7+i*7,expected,sizeof(expected)));
   expected[0]=i<4?0:i==4?65535:i+1;
   expected[3]=expected[0]*9;
   assert(!memcmp(out+512+i*7,expected,sizeof(expected)));
  }
  cpu->Unmap(0,nullptr);
 }
 if(debug){
 ComPtr<ID3D12InfoQueue> info;
 check(d.As(&info));
 bool failed=false;
 for(UINT64 i=0;i<info->GetNumStoredMessages();i++){
  SIZE_T size=0;check(info->GetMessage(i,nullptr,&size));
  auto msg=(D3D12_MESSAGE*)malloc(size);assert(msg);
  check(info->GetMessage(i,msg,&size));puts(msg->pDescription);
  failed|=msg->Severity<=D3D12_MESSAGE_SEVERITY_WARNING;
  free(msg);
 }
 assert(!failed);puts("Debug layer clean");
 }
 CloseHandle(event);puts("390 GPU argument pairs OK");
}
