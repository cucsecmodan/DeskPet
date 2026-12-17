a = Analysis(['cutout.py'], excludes=['torch','tensorflow','scipy','matplotlib','pandas','cv2','onnx','IPython','tkinter','pytest','sympy','sklearn','transformers'])
a.binaries = [b for b in a.binaries if not any(key in b[0].lower() for key in ('cublas','cufft','providers_cuda','providers_tensorrt'))]
pyz = PYZ(a.pure)
exe = EXE(pyz, a.scripts, [], exclude_binaries=True, name='cutout', console=True, upx=False)
coll = COLLECT(exe, a.binaries, a.datas, name='cutout', upx=False)
