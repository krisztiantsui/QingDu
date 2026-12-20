ObjC.import('Foundation')
ObjC.import('Vision')
function run(argv) {
  const request = $.VNRecognizeTextRequest.alloc.init
  request.recognitionLevel = 0
  request.recognitionLanguages = $(['zh-Hans','en-US'])
  request.usesLanguageCorrection = true
  const image = $.NSURL.fileURLWithPath(argv[0])
  const handler = $.VNImageRequestHandler.alloc.initWithURLOptions(image,$({}))
  const error = Ref()
  if (!handler.performRequestsError($([request]),error)) throw Error('OCR failed')
  const results = request.results, lines=[]
  for(let i=0;i<results.count;i++){
    const words=results.objectAtIndex(i).topCandidates(1)
    if(words.count)lines.push(ObjC.unwrap(words.objectAtIndex(0).string))
  }
  return lines.join('\n')
}
