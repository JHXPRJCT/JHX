// One draw per group, ordered as in the source. Host binds a separate
// line-list or triangle-list PSO per batch. All offsets are element offsets.
struct Group { uint baseVertex, vertices, firstPrim, primitives; };
struct Primitive { uint a,b,c,culled; };
struct Draw { uint count, instances, firstIndex, base, firstInstance; };
#ifndef CPU_TEST
cbuffer Limits : register(b0) {
 uint groups, vertexCount, primitiveCount, width;
};
StructuredBuffer<Group> inputGroups : register(t0);
StructuredBuffer<Primitive> prims : register(t1);
RWStructuredBuffer<uint> indices : register(u0);
RWStructuredBuffer<Draw> draws : register(u1);
[numthreads(64,1,1)]
void expand(uint id : SV_DispatchThreadID)
#else
void expand(uint id)
#endif
{
 if(id>=groups)return;
 Draw d={0,1,0,0,0};
 draws[id]=d;
 Group g=inputGroups[id];
 if((width!=2 && width!=3) || g.vertices>256 || g.primitives>256 ||
    g.baseVertex>vertexCount || g.vertices>vertexCount-g.baseVertex ||
    g.firstPrim>primitiveCount || g.primitives>primitiveCount-g.firstPrim ||
    primitiveCount>0xffffffffu/width)return;
 d.firstIndex=g.firstPrim*width;
 for(uint i=0;i<g.primitives;i++){
  Primitive p=prims[g.firstPrim+i];
  if(p.culled!=0)continue;
  if(p.a>=g.vertices || p.b>=g.vertices || (width==3 && p.c>=g.vertices))return;
  uint dst=d.firstIndex+d.count;
  indices[dst]=g.baseVertex+p.a;
  indices[dst+1]=g.baseVertex+p.b;
  if(width==3)indices[dst+2]=g.baseVertex+p.c;
  d.count+=width;
 }
 draws[id]=d;
}
