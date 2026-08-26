# Ghidra script (for headless postScript) - same as Python sample earlier
from ghidra.program.model.listing import FunctionIterator
import os

fout = open(os.path.join(os.getcwd(), "ghidra_functions.txt"), "w")
fm = currentProgram.getFunctionManager()
it = fm.getFunctions(True)
for func in it:
    fout.write("%s %s\n" % (func.getName(), func.getEntryPoint()))
fout.close()
