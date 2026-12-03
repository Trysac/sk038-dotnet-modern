# POSIX awk rules SK038-R01..SK038-R03 for dotnet-modern Lite
BEGIN {
    hits = 0
}
{
    line = $0
    sub(/\/\/.*$/, "", line)

    if (line ~ /\.Result([^A-Za-z0-9_]|$)/ || line ~ /\.Wait[[:space:]]*\(/ || line ~ /GetAwaiter[[:space:]]*\([[:space:]]*\)[[:space:]]*\.[[:space:]]*GetResult[[:space:]]*\(/) {
        printf "%s:%d: SK038-R01 Synchronous blocking on async task (.Result/.Wait()/GetResult())\n", FILENAME, FNR
        hits++
    }
    if (line ~ /async[[:space:]]+void[[:space:]]+[A-Za-z0-9_]+[[:space:]]*\(/ && line !~ /EventArgs/) {
        printf "%s:%d: SK038-R02 Avoid async void outside event handlers\n", FILENAME, FNR
        hits++
    }
    if (line ~ /new[[:space:]]+HttpClient[[:space:]]*\(/) {
        printf "%s:%d: SK038-R03 Direct new HttpClient() instantiation; use IHttpClientFactory\n", FILENAME, FNR
        hits++
    }
}
END {
    if (hits > 0) {
        exit 1
    }
    exit 0
}
