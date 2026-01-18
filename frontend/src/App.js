import React from 'react';
import './App.css';

function App() {
  const handleDownload = async () => {
    try {
      // Get the download URL from backend
      const response = await fetch('https://localhost:7096/api/download?fileId=123');
      if (!response.ok) throw new Error('Failed to get download URL');
      const data = await response.json();
      const downloadUrl = data.url;

      // Download from the URL
      const fileResponse = await fetch(downloadUrl);
      if (!fileResponse.ok) throw new Error('Download failed');
      const blob = await fileResponse.blob();
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'downloaded.pdf';
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (error) {
      alert('Download failed: ' + error.message);
    }
  };

  return (
    <div className="App">
      <header className="App-header">
        <h1>POC Download File (Pre-signed URL)</h1>
        <p>Download directly from blob storage</p>
        <button onClick={handleDownload}>Download PDF</button>
      </header>
    </div>
  );
}

export default App;