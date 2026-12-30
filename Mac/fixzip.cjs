const fs=require('fs'),assert=require('assert'),z=require('zlib')
const file=process.argv[2],arm=process.argv[3]==='arm64',b=fs.readFileSync(file)
let end=b.lastIndexOf(Buffer.from('504b0506','hex')),ptr=b.readUInt32LE(end+16),links=0,arch=0,count=0
for(let n=0;n<b.readUInt16LE(end+10);n++){
 assert.equal(b.readUInt32LE(ptr),0x02014b50);b[ptr+5]=3
 let l=b.readUInt16LE(ptr+28),name=b.toString('utf8',ptr+46,ptr+46+l),mode=b.readUInt16LE(ptr+40)
 const local=b.readUInt32LE(ptr+42),from=local+30+b.readUInt16LE(local+26)+b.readUInt16LE(local+28)
 let data=b.subarray(from,from+b.readUInt32LE(ptr+20))
 if(b.readUInt16LE(ptr+10)===8)data=z.inflateRawSync(data)
 assert.equal(data.length,b.readUInt32LE(ptr+24))
 if((mode&0xf000)===0xa000){assert(!data.toString().startsWith('/'));links++}
 if(name.endsWith('/MacOS/Pear')||name.endsWith('/MacOS/Electron')){
 assert(mode&0o111);assert.equal(data.readUInt32LE(0),0xfeedfacf);assert.equal(data.readUInt32LE(4),arm?0x100000c:0x1000007);arch++
 }
 if(name.startsWith('小梨子千川助手.app/Contents/Resources/app/')){
 assert(data.equals(fs.readFileSync(name.split('/').pop())));count++
 }
 ptr+=46+l+b.readUInt16LE(ptr+30)+b.readUInt16LE(ptr+32)
}
assert(links>3);assert.equal(arch,2);assert.equal(count,11);assert.equal(ptr,end)
fs.writeFileSync(file,b);console.log('validated',process.argv[3],links,'symlinks',count,'assets')
