// Encode the fixed-step in-game shots with the game's own stereo soundtrack.
#import <AVFoundation/AVFoundation.h>
#import <AppKit/AppKit.h>
#import <unistd.h>

static NSURL *url(NSString *p){return [NSURL fileURLWithPath:p];}
static void check(BOOL good,NSError *error){
    if(!good){NSLog(@"Reel failed %@",error);exit(1);}
}
static void sound(AVMutableComposition *film,NSString *clip,double start,double gain,NSMutableArray *mix){
    AVAsset *file=[AVAsset assetWithURL:url([NSString stringWithFormat:@"game/Data/%@.wav",clip])];
    AVMutableCompositionTrack *track=[film addMutableTrackWithMediaType:AVMediaTypeAudio preferredTrackID:kCMPersistentTrackID_Invalid];
    NSError *err=nil;
    CMTime end=CMTimeMinimum(file.duration,CMTimeMakeWithSeconds(24-start,24000));
    BOOL ok=[track insertTimeRange:CMTimeRangeMake(kCMTimeZero,end) ofTrack:[file tracksWithMediaType:AVMediaTypeAudio].firstObject atTime:CMTimeMakeWithSeconds(start,24000) error:&err];
    check(ok,err);
    AVMutableAudioMixInputParameters *level=[AVMutableAudioMixInputParameters audioMixInputParametersWithTrack:track];
    [level setVolume:gain atTime:kCMTimeZero];
    if(start==0){
        [level setVolumeRampFromStartVolume:0 toEndVolume:gain timeRange:CMTimeRangeMake(kCMTimeZero,CMTimeMake(1,1))];
        [level setVolumeRampFromStartVolume:gain toEndVolume:0 timeRange:CMTimeRangeMake(CMTimeMake(22,1),CMTimeMake(2,1))];
    }
    [mix addObject:level];
}
int main(int argc,char **argv){@autoreleasepool {
    if(argc<3||argc>4)return 1;
    BOOL visits=argc==4&&strcmp(argv[3],"--visits")==0;
    BOOL rest=visits||(argc==4&&strcmp(argv[3],"--rest")==0);
    NSError *err=nil;
    NSURL *tmp=url(@(argv[1]));
    AVAssetWriter *writer=[[AVAssetWriter alloc]initWithURL:tmp fileType:AVFileTypeQuickTimeMovie error:&err];
    check(writer!=nil,err);
    int w=1600,h=960;
    NSDictionary *options=@{AVVideoCodecKey:AVVideoCodecTypeH264,AVVideoWidthKey:@(w),AVVideoHeightKey:@(h),
        AVVideoCompressionPropertiesKey:@{AVVideoAverageBitRateKey:@16000000,AVVideoExpectedSourceFrameRateKey:@25}};
    AVAssetWriterInput *input=[AVAssetWriterInput assetWriterInputWithMediaType:AVMediaTypeVideo outputSettings:options];
    AVAssetWriterInputPixelBufferAdaptor *feed=[AVAssetWriterInputPixelBufferAdaptor assetWriterInputPixelBufferAdaptorWithAssetWriterInput:input sourcePixelBufferAttributes:@{
        (id)kCVPixelBufferPixelFormatTypeKey:@(kCVPixelFormatType_32BGRA),(id)kCVPixelBufferWidthKey:@(w),(id)kCVPixelBufferHeightKey:@(h)}];
    [writer addInput:input];check([writer startWriting],writer.error);
    [writer startSessionAtSourceTime:kCMTimeZero];
    CGColorSpaceRef colors=CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
    for(int i=0;i<600;i++)@autoreleasepool{
        while(!input.readyForMoreMediaData){check(writer.status==AVAssetWriterStatusWriting,writer.error);usleep(3000);}
        CVPixelBufferRef buf=NULL;
        check(CVPixelBufferPoolCreatePixelBuffer(NULL,feed.pixelBufferPool,&buf)==kCVReturnSuccess,nil);
        CVPixelBufferLockBaseAddress(buf,0);
        CGContextRef ctx=CGBitmapContextCreate(CVPixelBufferGetBaseAddress(buf),w,h,8,CVPixelBufferGetBytesPerRow(buf),colors,kCGBitmapByteOrder32Little|kCGImageAlphaPremultipliedFirst);
        NSData *bytes=[NSData dataWithContentsOfFile:[NSString stringWithFormat:@".tools/%@/%04d.jpg",visits?@"visits-reel":rest?@"rest-reel":@"reel",i]];
        NSBitmapImageRep *image=[NSBitmapImageRep imageRepWithData:bytes];
        check(image!=nil,nil);
        double iw=CGImageGetWidth(image.CGImage),ih=CGImageGetHeight(image.CGImage);
        double scale=fmax(w/iw,h/ih);
        CGContextDrawImage(ctx,CGRectMake((w-iw*scale)/2,(h-ih*scale)/2,iw*scale,ih*scale),image.CGImage);
        float fade=fminf(1,fminf(i/10.f,(599-i)/24.f));
        if(rest)fade=fminf(fade,fminf((i%150)/8.f,(149-i%150)/8.f));
        if(fade<1){CGContextSetRGBFillColor(ctx,.01,.04,.05,1-fade);CGContextFillRect(ctx,CGRectMake(0,0,w,h));}
        CGContextRelease(ctx);CVPixelBufferUnlockBaseAddress(buf,0);
        check([feed appendPixelBuffer:buf withPresentationTime:CMTimeMake(i,25)],writer.error);CVPixelBufferRelease(buf);
    }
    CGColorSpaceRelease(colors);
    [input markAsFinished];
    dispatch_semaphore_t done=dispatch_semaphore_create(0);
    [writer finishWritingWithCompletionHandler:^{dispatch_semaphore_signal(done);}];
    dispatch_semaphore_wait(done,DISPATCH_TIME_FOREVER);
    check(writer.status==AVAssetWriterStatusCompleted,writer.error);
    AVMutableComposition *film=[AVMutableComposition composition];
    AVAsset *video=[AVAsset assetWithURL:tmp];
    check([film insertTimeRange:CMTimeRangeMake(kCMTimeZero,video.duration) ofAsset:video atTime:kCMTimeZero error:&err],err);
    NSMutableArray *mix=[NSMutableArray array];
    if(visits){
        sound(film,@"Sound/zen0",0,.79,mix);
        sound(film,@"Sound/harp0",0,.3,mix);
        sound(film,@"breeze",0,.15,mix);
        sound(film,@"Sound/purr",.52,.092,mix);
        sound(film,@"Sound/snore",6.91,.15,mix);
        sound(film,@"Sound/bird",20.16,.22,mix);
    }else if(rest){
        sound(film,@"Sound/zen2",0,.79,mix);
        sound(film,@"Sound/harp2",0,.32,mix);
        sound(film,@"breeze",0,.14,mix);
        sound(film,@"Sound/purr",.52,.083,mix);
    }else{
        sound(film,@"Sound/zen3",0,.89,mix);sound(film,@"breeze",0,.15,mix);
        sound(film,@"Sound/red-call",2.72,.24,mix);sound(film,@"bell5",6.46,.17,mix);
        sound(film,@"Sound/leaves",7.36,.18,mix);sound(film,@"Sound/splash",10.01,.22,mix);
        sound(film,@"Sound/rain",9.52,.045,mix);sound(film,@"Sound/bird",18.46,.21,mix);
        for(int i=0;i<8;i++)sound(film,@"Sound/step2",12.12+i*.22,.074,mix);
    }
    AVMutableAudioMix *audio=[AVMutableAudioMix audioMix];audio.inputParameters=mix;
    AVAssetExportSession *export=[[AVAssetExportSession alloc]initWithAsset:film presetName:AVAssetExportPresetHighestQuality];
    export.audioMix=audio;export.outputURL=url(@(argv[2]));export.outputFileType=AVFileTypeMPEG4;
    [export exportAsynchronouslyWithCompletionHandler:^{dispatch_semaphore_signal(done);}];
    dispatch_semaphore_wait(done,DISPATCH_TIME_FOREVER);
    check(export.status==AVAssetExportSessionStatusCompleted,export.error);
    AVAsset *out=[AVAsset assetWithURL:export.outputURL];
    check(out.tracks.count==2&&CMTimeGetSeconds(out.duration)>23.9,nil);
    NSLog(@"Ember: %.2f seconds, video + stereo",CMTimeGetSeconds(out.duration));
    return 0;
}}
