// Encode the native renderer's --preview frames into a looping GIF.
const sharp = require('sharp'), path = require('node:path');
async function encode(folder,out) {
  const frames = [];
  let w,h;
  for(let i=0;i<60;i++){
    const frame = await sharp(path.join(folder,'frame'+String(i).padStart(2,'0')+'.png')).removeAlpha().raw().toBuffer({resolveWithObject:true});
    w=frame.info.width; h=frame.info.height;
    frames.push(frame.data);
  }
  const raw = {width:w,height:h*frames.length,channels:3,pageHeight:h};
  await sharp(Buffer.concat(frames),{raw}).gif({loop:0,delay:Array(frames.length).fill(50),effort:4,dither:.54}).toFile(out);
  const meta=await sharp(out,{animated:true}).metadata();
  if(meta.pages!==frames.length || meta.pageHeight!==h)throw Error('Frame count or dimensions changed');
  console.log(meta.width, meta.pageHeight, meta.pages, 'frames');
}
encode(...process.argv.slice(2)).catch(err=>{console.error(err);process.exitCode=1});
