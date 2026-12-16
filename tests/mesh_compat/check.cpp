#include <cassert>
#include <cstdio>
using uint=unsigned;
#define CPU_TEST
uint groups=2,vertexCount=10,primitiveCount=4,width=3;
struct Group;struct Primitive;struct Draw;
extern Group inputGroups[];
extern Primitive prims[];
extern uint indices[];
extern Draw draws[];
#include "expand.hlsl"
static_assert(sizeof(Draw)==20);
Group inputGroups[]={{0,4,0,3},{4,6,3,1}};
Primitive prims[]={{2,1,0,0},{0,1,2,1},{3,2,1,0},{5,2,3,0}};
uint indices[13]={};
Draw draws[2]={};
int main(){
 indices[12]=99;
 expand(0);expand(1);expand(2);
 assert(draws[0].count==6 && indices[0]==2 && indices[2]==0 && indices[3]==3);
 assert(draws[1].firstIndex==9 && indices[9]==9 && indices[11]==7 && indices[12]==99);
 prims[2].c=4;expand(0);assert(!draws[0].count);
 width=2;expand(0);assert(draws[0].count==4 && indices[2]==3);
 width=0;expand(0);assert(!draws[0].count);
 width=3;inputGroups[1].firstPrim=~0u;expand(1);assert(!draws[1].count);
 inputGroups[1]={9,2,3,1};expand(1);assert(!draws[1].count);
 inputGroups[1]={4,6,3,1};prims[3].culled=1;expand(1);assert(!draws[1].count);
 puts("mesh expansion checks OK");
}
