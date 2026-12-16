//! Opt-in compute producer and vertex pulling for direct triangle mesh groups.
use super::*;
use larp_shader::{Container, FourCC, HwStage, emit::{HostShader, MeshRecord, MESH_OUTPUT_UAV}};

pub(crate) struct Pair {
    pub(crate) producer: HostPipeline,
    pub(crate) write: u32,
    pub(crate) read: u32,
    pub(crate) bytes: u32,
    pub(crate) vertices: u32,
}

fn synthetic(stage: &'static str, t: Translated) -> Arc<Shader> {
    Arc::new(Shader {
        stage, hash: blake3::hash(&t.host.dxil).to_hex()[..16].to_owned(),
        cull: false, shadow: false, container: Vec::new(),
        translated: Some(t).into(), unreplaced: Default::default(), quad: Default::default(),
    })
}

fn vertex(layout: &MeshRecord) -> Option<HostShader> {
    use std::fmt::Write;
    let mut code = format!("ByteAddressBuffer data : register(t{MESH_OUTPUT_UAV},space1);\nstruct Output {{\n");
    let mut body = String::new();
    let mut position = false;
    for (i,(name,index,comp,cols,prim)) in layout.fields.iter().enumerate() {
        if name.is_empty() || !name.bytes().all(|v| v.is_ascii_alphanumeric() || v == b'_') || !(1..=4).contains(cols) {
            return None;
        }
        let pos = name.eq_ignore_ascii_case("SV_Position");
        if pos && (*prim || *cols!=4 || *comp!=9 || *index!=0) { return None; }
        position |= pos;
        let (ty,cast) = match comp {9=>("float","asfloat"),4=>("int","asint"),5=>("uint",""),_=>return None};
        let flat = if *prim || *comp!=9 {"nointerpolation "} else {""};
        writeln!(code,"{flat}{ty}{cols} a{i} : {name}{index};").ok()?;
        let addr = if *prim {"p"} else {"v"};
        let suffix = if *cols==1 {String::new()} else {cols.to_string()};
        writeln!(body,"o.a{i}={cast}(data.Load{suffix}({addr}+{}));",4+i*16).ok()?;
    }
    if !position || layout.triangles==0 || layout.lanes==0 {return None;}
    writeln!(code,"}}; Output main(uint id:SV_VertexID) {{
      uint tri=id/3, base=(tri/{0})*{1}, p=base+(tri%{0})*{2};
      uint v=base+((data.Load(p)>>((id%3)*8))&255)*{2};
      Output o; {body} return o; }}",layout.triangles,layout.lanes*layout.stride(),layout.stride()).ok()?;
    let dxil=crate::host::compile(&code,windows::core::s!("main"),windows::core::s!("vs_5_1")).ok()?;
    Some(HostShader {
        stage:HwStage::Vs, dxil, user_data:vec![], samplers:vec![], static_samplers:vec![],
        root_cbvs:vec![], root_srvs:vec![MESH_OUTPUT_UAV], root_uavs:vec![], root_indexed_views:vec![],
        half_views:vec![],half_accesses:0,lds_meetings:[0;2],constant_reads:vec![],slot_views:vec![],
    })
}

pub(super) fn build(ms:&Arc<Shader>, ps:Option<&Arc<Shader>>, g:&GraphicsState, quad:bool, dynamic:bool)->Option<HostPipeline>{
    if !g.inputs.is_empty() || g.topology!=D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE || (quad && ps.is_none()) {return None;}
    crate::descriptor::host::probe_view_limit();
    let (cs,layout)=larp_shader::emit::mesh_compute(&ms.container).ok()?;
    let c=Container::parse(&ms.container).ok()?;
    let native=larp_shader::native_programs(c.part(FourCC::DXIL)?.data).ok()?;
    let mut translated=crate::pipeline::native_half(cs,native);
    translated.threads=Some([layout.lanes,1,1]);
    let mut producer=HostPipeline::build(&[synthetic("compute",translated)],None,false,false,false)?;
    let mut vs=crate::pipeline::native_half(vertex(&layout)?,vec![]);
    vs.stores=false;
    vs.stores_by_address=false;
    vs.stores_images=false;
    let mut shaders=vec![synthetic("vertex",vs)];
    shaders.extend(ps.cloned());
    let mut draw=HostPipeline::build(&shaders,Some(g),quad,dynamic,false)?;
    // Leave both private scratch descriptors out of the title root binding loop.
    let roots=&mut producer.stages.first_mut()?.root_uavs;
    let write=roots.remove(roots.iter().position(|r|r.0==MESH_OUTPUT_UAV)?).1;
    let (MESH_OUTPUT_UAV,read)=draw.stages.first_mut()?.root_srvs.pop()? else{return None};
    draw.mesh=true;
    draw.legacy=Some(Box::new(Pair{producer,read,write,bytes:layout.lanes*layout.stride(),vertices:layout.triangles*3}));
    Some(draw)
}

#[test]
fn pull_signature(){
    let mut layout=MeshRecord{lanes:32,triangles:8,fields:vec![("SV_Position".into(),0,9,4,false),("TEXCOORD".into(),1,9,2,false),("COLOR".into(),0,5,1,true)]};
    assert!(vertex(&layout).is_some());
    layout.fields[1].0.push(';');
    assert!(vertex(&layout).is_none());
}
