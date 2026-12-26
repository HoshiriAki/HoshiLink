import re,os
t=open(os.environ["H"]+"/mfobjects.h",encoding="utf-8").read().split("IMFAttributes : public IUnknown")[1].split("};")[0]
with open('attrs.inc','w') as f:
 for name,args in re.findall(r'virtual HRESULT STDMETHODCALLTYPE (\w+)\((.*?)\) = 0;',t,re.S):
  args=' '.join(args.split()).replace('void','void')
  params=','.join(re.findall(r'(\w+)$',a)[0] for a in args.split(',')) if args and args!='void' else ''
  print(f'HRESULT WINAPI {name}({args}) override {{return attrs->{name}({params});}}',file=f)
