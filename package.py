"""Create a portable classroom ZIP without private hosting configuration."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parent
with ZipFile(root / 'dist' / 'little-menace-source.zip', 'w', ZIP_DEFLATED) as archive:
    for name in ['index.html', 'styles.css', 'logic.js', 'app.js', 'source-code.js']:
        archive.write(root / 'dist' / name, name)
    archive.write(root / 'START-HERE.txt', 'START-HERE.txt')
print('Created dist/little-menace-source.zip')
