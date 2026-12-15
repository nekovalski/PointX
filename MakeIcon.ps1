# Compile the PointX target mark at native Windows icon sizes.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
public static class PointXIcon {
 static byte[] Frame(int size){
  int n=size*4;
  using(var src=new Bitmap(n,n,PixelFormat.Format32bppArgb))
  using(var g=Graphics.FromImage(src))
  using(var shape=new GraphicsPath()){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.ScaleTransform(n/256f,n/256f);
   shape.AddArc(4,4,126,126,180,90);
   shape.AddArc(126,4,126,126,270,90);
   shape.AddArc(126,126,126,126,0,90);
   shape.AddArc(4,126,126,126,90,90);
   shape.CloseFigure();
   using(var fill=new LinearGradientBrush(new Point(34,0),new Point(211,256),Color.FromArgb(164,114,255),Color.FromArgb(73,42,204))){
    fill.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(166,117,255),Color.FromArgb(120,76,241),Color.FromArgb(72,40,198)},Positions=new[]{0f,.52f,1f}};
    g.FillPath(fill,shape);
   }
   using(var rim=new Pen(Color.FromArgb(78,255,255,255),3))g.DrawPath(rim,shape);
   int stroke=size<=24?22:18;
   using(var ring=new Pen(Color.White,stroke))g.DrawEllipse(ring,52,52,152,152);
   g.FillEllipse(Brushes.White,97,97,62,62);
   using(var image=new Bitmap(size,size,PixelFormat.Format32bppArgb))
   using(var output=Graphics.FromImage(image))
   using(var ms=new MemoryStream()){
    output.InterpolationMode=InterpolationMode.HighQualityBicubic;
    output.PixelOffsetMode=PixelOffsetMode.HighQuality;
    output.DrawImage(src,new Rectangle(0,0,size,size),0,0,n,n,GraphicsUnit.Pixel);
    image.Save(ms,ImageFormat.Png);
    return ms.ToArray();
   }
  }
 }
 public static void Build(string dir){
  int[] sizes={16,20,24,32,40,48,64,96,128,256};
  var frames=Array.ConvertAll(sizes,Frame);
  using(var writer=new BinaryWriter(File.Create(Path.Combine(dir,"PointX.ico")))){
   writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
   int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    writer.Write((byte)sizes[i]);writer.Write((byte)sizes[i]);writer.Write((ushort)0);
    writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(frames[i].Length);writer.Write(offset);
    offset+=frames[i].Length;
   }
   foreach(var frame in frames)writer.Write(frame);
  }
  File.WriteAllBytes(Path.Combine(dir,"PointX-logo.png"),frames[frames.Length-1]);
 }
}
"@
[PointXIcon]::Build($PSScriptRoot)
