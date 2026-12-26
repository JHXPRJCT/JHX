use larp_gpu::overlay::perf::{size,key,Size};
fn main(){
 let start=match std::env::var("LARP_PERF_OVERLAY").unwrap().as_str(){
 "mini"=>1,"1"=>2,"0"=>0,_=>panic!()
 };
 assert_eq!(size(),Size::of(start));
 for n in 1..=6{
  key(true);
  assert_eq!(size(),Size::of(start+n));
  key(true);
  assert_eq!(size(),Size::of(start+n));
  key(false);
  assert_eq!(size(),Size::of(start+n));
 }
 println!("F9 start {start} OK");
}
