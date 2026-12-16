// Isolated GPU timing of JHX overlay on a 1080p SDR target. No game content.
#define NOMINMAX
#include <windows.h>
#include <d3d12.h>
#include <d3dcompiler.h>
#include <dxgi1_6.h>
#include <wrl/client.h>
#include <vector>
#include <algorithm>
#include <cstdio>
#include <cstring>
using Microsoft::WRL::ComPtr;
#define OK(call) do { HRESULT result=(call); if(FAILED(result)){printf("line %d %08x\n",__LINE__,(unsigned)result);return 1;} } while(0)
int main(){
 ComPtr<IDXGIFactory6> factory; OK(CreateDXGIFactory1(IID_PPV_ARGS(&factory)));
 ComPtr<IDXGIAdapter1> adapter;OK(factory->EnumAdapterByGpuPreference(0,DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,IID_PPV_ARGS(&adapter)));
 DXGI_ADAPTER_DESC1 desc{};adapter->GetDesc1(&desc);printf("GPU %ls\n",desc.Description);
 ComPtr<ID3D12Device> d; OK(D3D12CreateDevice(adapter.Get(),D3D_FEATURE_LEVEL_12_0,IID_PPV_ARGS(&d)));
 ComPtr<ID3D12CommandQueue> q;D3D12_COMMAND_QUEUE_DESC qd{};OK(d->CreateCommandQueue(&qd,IID_PPV_ARGS(&q)));
 ComPtr<ID3D12CommandAllocator> alloc;OK(d->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,IID_PPV_ARGS(&alloc)));
 ComPtr<ID3D12GraphicsCommandList> list;OK(d->CreateCommandList(0,D3D12_COMMAND_LIST_TYPE_DIRECT,alloc.Get(),nullptr,IID_PPV_ARGS(&list)));
 ComPtr<ID3DBlob> vs,ps;
 OK(D3DCompileFromFile(L"overlay.hlsl",nullptr,nullptr,"corner","vs_5_1",D3DCOMPILE_OPTIMIZATION_LEVEL3,0,&vs,nullptr));
 OK(D3DCompileFromFile(L"overlay.hlsl",nullptr,nullptr,"shade","ps_5_1",D3DCOMPILE_OPTIMIZATION_LEVEL3,0,&ps,nullptr));
 ComPtr<ID3D12RootSignature> rs;OK(d->CreateRootSignature(0,ps->GetBufferPointer(),ps->GetBufferSize(),IID_PPV_ARGS(&rs)));
 D3D12_GRAPHICS_PIPELINE_STATE_DESC p{};p.pRootSignature=rs.Get();p.VS={vs->GetBufferPointer(),vs->GetBufferSize()};p.PS={ps->GetBufferPointer(),ps->GetBufferSize()};
 p.BlendState.RenderTarget[0]={TRUE,FALSE,D3D12_BLEND_SRC_ALPHA,D3D12_BLEND_INV_SRC_ALPHA,D3D12_BLEND_OP_ADD,D3D12_BLEND_ZERO,D3D12_BLEND_ONE,D3D12_BLEND_OP_ADD,D3D12_LOGIC_OP_NOOP,7};
 p.RasterizerState.FillMode=D3D12_FILL_MODE_SOLID;p.RasterizerState.CullMode=D3D12_CULL_MODE_NONE;p.RasterizerState.DepthClipEnable=TRUE;
 p.SampleMask=~0u;p.PrimitiveTopologyType=D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;p.NumRenderTargets=1;p.RTVFormats[0]=DXGI_FORMAT_R8G8B8A8_UNORM;p.SampleDesc.Count=1;
 ComPtr<ID3D12PipelineState> pipe; OK(d->CreateGraphicsPipelineState(&p,IID_PPV_ARGS(&pipe)));
 D3D12_HEAP_PROPERTIES heap{};heap.Type=D3D12_HEAP_TYPE_DEFAULT;heap.CreationNodeMask=heap.VisibleNodeMask=1;
 D3D12_RESOURCE_DESC r{};r.Dimension=D3D12_RESOURCE_DIMENSION_TEXTURE2D;r.Width=1920;r.Height=1080;r.DepthOrArraySize=r.MipLevels=1;r.Format=p.RTVFormats[0];r.SampleDesc.Count=1;r.Flags=D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;
 ComPtr<ID3D12Resource> target; OK(d->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&r,D3D12_RESOURCE_STATE_COPY_DEST,nullptr,IID_PPV_ARGS(&target)));
 D3D12_DESCRIPTOR_HEAP_DESC hd{};hd.NumDescriptors=1;hd.Type=D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
 ComPtr<ID3D12DescriptorHeap> dh;OK(d->CreateDescriptorHeap(&hd,IID_PPV_ARGS(&dh)));auto rtv=dh->GetCPUDescriptorHandleForHeapStart();d->CreateRenderTargetView(target.Get(),nullptr,rtv);
 heap.Type=D3D12_HEAP_TYPE_UPLOAD;r.Dimension=D3D12_RESOURCE_DIMENSION_BUFFER;r.Flags=D3D12_RESOURCE_FLAG_NONE;r.Format=DXGI_FORMAT_UNKNOWN;r.Height=1;r.Layout=D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
 ComPtr<ID3D12Resource> panels[2];UINT w[]={624,552},h[]={440,238};
 for(int m=0;m<2;m++){
   r.Width=w[m]*h[m]*4;OK(d->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&r,D3D12_RESOURCE_STATE_GENERIC_READ,nullptr,IID_PPV_ARGS(&panels[m])));
   FILE* f=nullptr;if(fopen_s(&f,m?"startup.rgba":"f9.rgba","rb"))return 2;
   void* ptr;OK(panels[m]->Map(0,nullptr,&ptr));if(fread(ptr,1,r.Width,f)!=r.Width)return 3;panels[m]->Unmap(0,nullptr);fclose(f);
 }
 constexpr UINT samples=180,count=samples*2*3;
 D3D12_QUERY_HEAP_DESC query{D3D12_QUERY_HEAP_TYPE_TIMESTAMP,count,0};ComPtr<ID3D12QueryHeap> times;OK(d->CreateQueryHeap(&query,IID_PPV_ARGS(&times)));
 ComPtr<ID3D12Resource> data;heap.Type=D3D12_HEAP_TYPE_READBACK;r.Width=count*8;OK(d->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&r,D3D12_RESOURCE_STATE_COPY_DEST,nullptr,IID_PPV_ARGS(&data)));
 D3D12_RESOURCE_BARRIER b{};b.Transition.pResource=target.Get();b.Transition.StateBefore=D3D12_RESOURCE_STATE_COPY_DEST;b.Transition.StateAfter=D3D12_RESOURCE_STATE_RENDER_TARGET;
 D3D12_VIEWPORT vp{0,0,1920,1080,0,1}; UINT idx=0;
 for(int n=0;n<samples;n++)for(int k=0;k<3;k++){
   list->EndQuery(times.Get(),D3D12_QUERY_TYPE_TIMESTAMP,idx++);
   if(k){
     int m=k-1;UINT x=m?684:16,y=m?421:16;
     struct {UINT x,y,pitch,linear,width,height,pq;float white,iw,ih,drift;UINT full;} c{x,y,4*w[m],0,w[m],h[m],0,200,1.f/1920,1.f/1080,0,(UINT)m};
     D3D12_RECT rc=m?D3D12_RECT{0,0,1920,1080}:D3D12_RECT{16,16,640,456};
     list->ResourceBarrier(1,&b);list->SetGraphicsRootSignature(rs.Get());list->SetPipelineState(pipe.Get());
     list->SetGraphicsRoot32BitConstants(0,12,&c,0);list->SetGraphicsRootShaderResourceView(1,panels[m]->GetGPUVirtualAddress());
     list->OMSetRenderTargets(1,&rtv,FALSE,nullptr);list->RSSetViewports(1,&vp);list->RSSetScissorRects(1,&rc);
     list->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);list->DrawInstanced(3,1,0,0);
     std::swap(b.Transition.StateBefore,b.Transition.StateAfter); list->ResourceBarrier(1,&b);std::swap(b.Transition.StateBefore,b.Transition.StateAfter);
   }
   list->EndQuery(times.Get(),D3D12_QUERY_TYPE_TIMESTAMP,idx++);
 }
 list->ResolveQueryData(times.Get(),D3D12_QUERY_TYPE_TIMESTAMP,0,count,data.Get(),0);
 OK(list->Close());ID3D12CommandList* batch[]={list.Get()};q->ExecuteCommandLists(1,batch);
 ComPtr<ID3D12Fence> fence;OK(d->CreateFence(0,D3D12_FENCE_FLAG_NONE,IID_PPV_ARGS(&fence)));OK(q->Signal(fence.Get(),1));OK(fence->SetEventOnCompletion(1,nullptr));
 UINT64 freq;OK(q->GetTimestampFrequency(&freq));void* buf;OK(data->Map(0,nullptr,&buf));auto t=(UINT64*)buf;
 for(int k=0;k<3;k++){
   std::vector<double> v;for(int n=30;n<samples;n++){int i=n*6+k*2;v.push_back((t[i+1]-t[i])*1000./freq);}
   std::sort(v.begin(),v.end());printf("%s n=%zu median=%.5f ms p95=%.5f ms\n",k?(k==1?"F9":"Startup"):"Empty",v.size(),v[75],v[142]);
 }
 data->Unmap(0,nullptr);
}
