package generator

import (
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func TestOperationDeprecationDocs(t *testing.T) {
	t.Parallel()
	const spec = `{
        "openapi":"3.1.0", "info":{"title":"Test","version":"1"},
        "paths":{"/widgets":{
            "get":{"operationId":"listWidgets","tags":["Widgets"],"description":"Lists widgets.",
                "deprecated":true,"x-deprecation-notice":"Old notice",
                "x-deprecation":{"date":"2027-01-01","sunset":"2027-07-01","description":"Move to <v2>.",
                    "successor-version":"/v2/widgets","documentation":"https://example.com/guide?a=1&b=2"},
                "responses":{"204":{"description":"OK"}}},
            "post":{"operationId":"createWidget","tags":["Widgets"],"deprecated":true,
                "x-deprecation-notice":"Legacy notice","responses":{"204":{"description":"OK"}}},
            "delete":{"operationId":"deleteWidgets","tags":["Widgets"],
                "x-deprecation":{"documentation":"/policy"},"responses":{"204":{"description":"OK"}}}
        }}
    }`
	dir := t.TempDir()
	g := New(Config{OutputDir: dir, Namespace: "Example"})
	if err := g.Run(mustBuildV3Document(t, spec)); err != nil {
		t.Fatal(err)
	}
	data, err := os.ReadFile(filepath.Join(dir, "Widgets", "WidgetsClient.g.cs"))
	if err != nil {
		t.Fatal(err)
	}
	source := string(data)
	for _, want := range []string{"Lists widgets.", "Deprecated. Move to &lt;v2&gt;.", "Deprecation on 2027-01-01.", "Sunset on 2027-07-01.", "Use /v2/widgets instead.", "https://example.com/guide?a=1&amp;b=2", "Deprecated. Legacy notice", "/policy"} {
		if strings.Count(source, want) < 2 {
			t.Errorf("expected %q on both variants", want)
		}
	}
	if strings.Contains(source, "Old notice") || strings.Count(source, "Deprecated.") != 4 {
		t.Error("unexpected deprecation marker or duplicate notice")
	}

}
