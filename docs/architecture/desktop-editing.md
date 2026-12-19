# Desktop element editing

The visualizer keeps diagram XML read-only while the side panel edits
application metadata. The panel opens for tasks, gateways, start/end events,
sequence and message flows, associations, text annotations, groups, labels,
lane sets, and other supported BPMN business elements. Task panels expose
Input, Output, Recursos necessários, Instruções, Descrição, and attachments.
Start, end, gateway, and other previously supported non-task elements expose
Descrição, Instruções, and attachments. Flows, associations, annotations,
groups, labels, and lane sets expose only Descrição and Instruções. A
metadata save is separate from an attachment upload: upload confirmation
invalidates only the task query and does not mark text fields as dirty.

The selected element and type are supplied by the BPMN viewer. Markers indicate
whether a supported element has any metadata, and the unsaved badge is shown
only for pending text changes. Guest users see the same values and download
actions but cannot mutate them.
