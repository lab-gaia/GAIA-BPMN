(() => {
  const details = document.getElementById('details');
  const viewer = new BpmnJS({ container: '#canvas' });
  const byId = new Map(exportData.elements.map(element => [element.id, element]));
  const addText = (parent, tag, value, className) => {
    const node = document.createElement(tag);
    node.textContent = value;
    if (className) node.className = className;
    parent.appendChild(node);
    return node;
  };
  function show(element) {
    const data = byId.get(element.id) || {};
    details.replaceChildren();
    addText(details, 'h2', data.name || element.businessObject?.name || element.id);
    addText(details, 'span', element.id, 'element-id');
    for (const [label, key] of [['Descrição', 'description'], ['Entrada', 'input'], ['Saída', 'output'], ['Recursos necessários', 'resources'], ['Instruções', 'instructions']]) {
      const section = addText(details, 'section', '', 'field');
      addText(section, 'h3', label);
      addText(section, 'p', data[key] || 'Não informado.');
    }
    const section = addText(details, 'section', '', 'field');
    addText(section, 'h3', 'Anexos');
    if (!data.attachments?.length) { addText(section, 'p', 'Nenhum anexo.'); return; }
    const list = document.createElement('ul');
    section.appendChild(list);
    for (const attachment of data.attachments) {
      const item = document.createElement('li');
      list.appendChild(item);
      if (attachment.path) {
        const link = addText(item, 'a', attachment.name);
        link.href = attachment.path;
        link.setAttribute('download', attachment.name);
      } else addText(item, 'span', `${attachment.name} (arquivo indisponível)`);
    }
  }
  viewer.on('element.click', event => {
    const element = event.element;
    const type = element.type;
    const selectable = type === 'label'
      || (type.startsWith('bpmn:') && !['bpmn:Process', 'bpmn:Collaboration', 'bpmn:Definitions'].includes(type));
    if (selectable) show(element);
  });
  const canvas = viewer.get('canvas');
  document.getElementById('zoom-in').onclick = () => canvas.zoom(canvas.zoom() * 1.2);
  document.getElementById('zoom-out').onclick = () => canvas.zoom(canvas.zoom() / 1.2);
  document.getElementById('zoom-fit').onclick = () => canvas.zoom('fit-viewport');
  viewer.importXML(exportData.xml).then(() => canvas.zoom('fit-viewport')).catch(() => { document.getElementById('diagram-error').hidden = false; });
})();
