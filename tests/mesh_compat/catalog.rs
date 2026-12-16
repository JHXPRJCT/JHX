use larp_shader::{emit::{self,validator::Validator},Container,FourCC,HwStage,native_programs};
fn main(){
 let bytes=std::fs::read(std::env::args().nth(1).unwrap()).unwrap();
 assert_eq!(&bytes[..8],b"VICPSHD1");
 let mut validator=Validator::load(Validator::default_path().as_deref()).unwrap();
 let mut at=8;
 let(mut total,mut mesh,mut good,mut prim,mut wide)=(0,0,0,0,0);
 while at+4<=bytes.len(){
  let len=u32::from_le_bytes(bytes[at..at+4].try_into().unwrap()) as usize;
  at+=4;
  let raw=&bytes[at..at+len]; at+=len;total+=1;
  let Ok(c)=Container::parse(raw) else{continue};
  let Some(part)=c.part(FourCC::DXIL) else{continue};
  if part.data.get(2..4)!=Some(&[13,0]){continue}
  let Ok(native)=native_programs(part.data) else{continue};
  let Some(ms)=native.iter().find(|p|p.stage==HwStage::Ms) else{continue};
  mesh+=1;wide+=ms.wave64 as usize;
  let before=emit::translate(raw).map(|s|s.dxil);
  match emit::mesh_compute(raw){
   Err(e)=>println!("{total} emit {e}"),
   Ok((mut cs,layout))=>{
    let pos=layout.fields.iter().any(|f|f.0.eq_ignore_ascii_case("SV_Position"));
    prim+=layout.fields.iter().any(|f|f.4) as usize;
    match validator.validate(&mut cs.dxil){
      Ok(()) if pos=>{good+=1;if good==1{println!("first {:?}",layout.fields);}},
      other=>println!("{total} position={pos} validation={other:?}"),
    }
   }
  }
  assert!(before==emit::translate(raw).map(|s|s.dxil));
 }
 println!("containers {total} mesh {mesh} wave64 {wide} primitive {prim} validated {good}");
 assert!(good>0 && good==mesh);
}
