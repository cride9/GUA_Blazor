@echo off
cd /d "%~dp0"
py -3.12 -m venv venv || goto :failed
call venv\Scripts\activate.bat
python -m pip install --upgrade pip
pip install torch torchaudio --index-url https://download.pytorch.org/whl/cu128 || goto :failed
pip install -r requirements.txt || goto :failed
echo Done. Start the voices with start.bat
pause
exit /b 0
:failed
echo Setup failed. Is Python 3.12 installed?
pause
exit /b 1
